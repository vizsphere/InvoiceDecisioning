# Running on Azure

The [README](README.md) runs everything on your own machine. This guide runs the same code on Azure, step by step:

1. Create the Azure resources with Terraform.
2. Try the Azure model from your own machine.
3. Build the app as a container and run it on Azure.

The code is the same in both places. Only two things change: the model runs in **Azure AI Foundry** instead of Ollama, and the app runs as an **Azure Container Apps job** instead of on your machine.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"background": "#FFFFFF", "primaryColor": "#E8F1FB", "primaryTextColor": "#0F172A", "primaryBorderColor": "#1D4ED8", "lineColor": "#5B6B7B", "edgeLabelBackground": "#FFFFFF", "fontFamily": "Segoe UI, Arial, sans-serif", "fontSize": "15px"}}}%%
flowchart LR
    U(["You"]):::human -->|"upload invoices"| S[("File share<br/>inbox · audit log")]:::store
    U -->|"start"| J["Agent<br/>Container Apps job"]:::step
    S <--> J
    J -->|"PDF, scan, HTML"| D["Docling<br/>private container app"]:::step
    J -->|"read the invoice"| F["Azure AI Foundry<br/>model"]:::step
    R[("Container registry")]:::store -.->|"image"| J
    classDef step  fill:#E8F1FB,stroke:#1D4ED8,stroke-width:1.5px,color:#0F172A
    classDef human fill:#FFF4E5,stroke:#C2410C,stroke-width:1.5px,color:#0F172A
    classDef store fill:#F1F5F9,stroke:#475569,stroke-width:1.5px,color:#0F172A
```

## What gets created

Everything is in [`terraform/`](terraform), in one resource group.

| Resource | What it does | File |
|---|---|---|
| Managed identity | The agent signs in with it, so the app holds no keys | [main.tf](terraform/main.tf) |
| Azure AI Foundry, with a project and a model deployment | Reads the invoices. The default model is `gpt-4.1-mini`. API keys are switched off | [foundry.tf](terraform/foundry.tf) |
| Storage account with a file share | The `inbox` folder for invoices, and the audit log | [storage.tf](terraform/storage.tf) |
| Container registry | Holds the app's image | [apps.tf](terraform/apps.tf) |
| Container Apps environment and Log Analytics | Runs the containers and keeps their logs | [apps.tf](terraform/apps.tf) |
| Docling container app | Converts PDFs, scans and HTML to text. Only the agent can reach it | [apps.tf](terraform/apps.tf) |
| Container Apps job | The agent. It decides every invoice in the inbox, then stops | [apps.tf](terraform/apps.tf) |

The rules, the company records and the approval queue stay inside the app, as in the local demo.

**Cost:** these resources cost money while they exist. Docling runs all the time by default, and the model is paid per use. Delete everything when you're done (see [step 8](#step-8-delete-everything)).

## What you need

- An Azure subscription, with permission to create role assignments (Owner, or Contributor and User Access Administrator)
- [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli)
- [Terraform](https://developer.hashicorp.com/terraform/install) 1.6 or later
- The [.NET 10 SDK](https://dotnet.microsoft.com/download), for step 3

The commands are for PowerShell, run from the top folder `InvoiceDecisioning` unless a step says otherwise. In Bash, write `RG=$(terraform output -raw resource_group)` instead of `$RG = terraform output -raw resource_group`.

## Step 1: sign in to Azure

```powershell
az login
az account show --query "{name:name, id:id}" -o table
```

If this isn't the subscription you want, run `az account set --subscription "<name or id>"`.

## Step 2: create the resources

```powershell
cd terraform
copy terraform.tfvars.example terraform.tfvars
```

Open `terraform.tfvars` and set `subscription_id` to the id from step 1. Leave `container_image` empty for now. If your region doesn't offer the model, change `location` (or `model_name` and `model_version`).

```powershell
terraform init
terraform plan
terraform apply
```

Read the plan, then type `yes`. This creates everything except the agent's job, which needs an image first (step 5).

Wait a few minutes after it finishes. New role assignments take a little while to work.

## Step 3: try the Azure model from your machine

Terraform gave your own account permission to use the model, so the app can sign in as you:

```powershell
$env:FOUNDRY_ENDPOINT = terraform output -raw foundry_endpoint
$env:FOUNDRY_DEPLOYMENT = terraform output -raw foundry_deployment
cd ..
dotnet run --project src/InvoiceDecisioning -- --foundry
```

This is the usual menu, but the Azure model reads the invoices. Try `1` and `18`.

Then score the agent with this model:

```powershell
dotnet run --project src/InvoiceDecisioning -- --eval --foundry
```

**Do this before you rely on a new model.** Every model makes different mistakes. Use it only if the false-approve rate is 0% and every check passes.

## Step 4: build the app's image

Azure builds the image from this folder, so you don't need Docker on your machine:

```powershell
$ACR = terraform -chdir=terraform output -raw registry_name
az acr build --registry $ACR --image invoice-decisioning:1.0 .
```

The [Dockerfile](Dockerfile) runs the tests first, so a broken change never becomes an image.

## Step 5: create the agent's job

Get the registry's address:

```powershell
terraform -chdir=terraform output -raw registry_server
```

In `terraform/terraform.tfvars`, set the image, using that address:

```hcl
container_image = "<registry address>/invoice-decisioning:1.0"
```

Then apply again:

```powershell
cd terraform
terraform apply
cd ..
```

## Step 6: put invoices in the inbox

Upload some of the sample invoices to the `inbox` folder of the file share:

```powershell
$RG  = terraform -chdir=terraform output -raw resource_group
$SA  = terraform -chdir=terraform output -raw storage_account
$KEY = az storage account keys list -g $RG -n $SA --query "[0].value" -o tsv

az storage file upload-batch --account-name $SA --account-key $KEY `
  --destination work --destination-path inbox --source data/originals --pattern "INV-0*"
```

This uploads invoices 1 to 9: PDFs and HTML emails. Your own invoices work the same way.

## Step 7: run the agent

```powershell
$JOB = terraform -chdir=terraform output -raw job_name
az containerapp job start -g $RG -n $JOB
az containerapp job execution list -g $RG -n $JOB -o table
```

Run the last command again until the status is `Succeeded`.

**See the decisions:** in the Azure portal, open the job, then **Execution history**, then **Console logs**. You see the same lines as `--batch` on your machine:

```text
  Approve INV-01-clean-office-supplies                   696.00  clean
  Deny    INV-05-gift-cards-blocked-category             250.00  R07, R10
  Deny    INV-06-blocked-vendor                        1,080.00  R04, R09
```

**Check the audit log:** download it, and check it with the app on your machine:

```powershell
az storage file download --account-name $SA --account-key $KEY `
  --share-name work --path audit.jsonl --dest out/azure-audit.jsonl

$env:AUDIT_FILE = "out/azure-audit.jsonl"
dotnet run --project src/InvoiceDecisioning -- --verify-audit
```

If you start the job again, the same invoices go to a person as duplicates, because they were approved before. That is the duplicate check at work. To start fresh, delete `audit.jsonl` from the file share.

## Step 8: delete everything

```powershell
cd terraform
terraform destroy
```

This deletes the resource group and everything in it, including the audit log.

## When something goes wrong

| Problem | What to do |
|---|---|
| `401`, `403` or `AuthenticationFailedException` from Foundry | Run `az login` again, and wait a few minutes after `terraform apply` for the roles to work |
| `DeploymentNotFound` | `FOUNDRY_DEPLOYMENT` must be the name from `terraform output foundry_deployment` |
| The model isn't available in the region | Change `location`, or `model_name` and `model_version`, in `terraform.tfvars` |
| The job fails to pull its image | Check `container_image` in `terraform.tfvars`, and that step 4 finished |
| The job fails with "Docling … did not convert" | Docling may still be starting. Wait a few minutes and start the job again. Nothing was decided, so nothing is lost |
| `terraform validate` says "Plugin did not respond … certificate" | A local security tool is checking Terraform's traffic. Set `$env:TF_DISABLE_PLUGIN_TLS = "1"` and try again |

## Before using it with real invoices

This is a demo. Before real money depends on it, a team would also:

- connect the real payment system, approval queue and company records, instead of the stand-ins in `Infrastructure/Finance`
- keep the audit log in storage that can't be changed or deleted
- put the resources on a private network
- keep the Terraform state in shared, locked storage
