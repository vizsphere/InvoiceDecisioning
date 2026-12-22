# Container Apps: Docling as a small private service, and the agent as a job you start when needed.

resource "azurerm_log_analytics_workspace" "logs" {
  name                = "log-${local.name}"
  location            = azurerm_resource_group.rg.location
  resource_group_name = azurerm_resource_group.rg.name
  sku                 = "PerGB2018"
  retention_in_days   = 30
  tags                = var.tags
}

resource "azurerm_container_registry" "acr" {
  name                = "acr${local.name}"
  location            = azurerm_resource_group.rg.location
  resource_group_name = azurerm_resource_group.rg.name
  sku                 = "Basic"
  admin_enabled       = false
  tags                = var.tags
}

resource "azurerm_role_assignment" "agent_pulls_image" {
  scope                = azurerm_container_registry.acr.id
  role_definition_name = "AcrPull"
  principal_id         = azurerm_user_assigned_identity.agent.principal_id
  principal_type       = "ServicePrincipal"
}

resource "azurerm_container_app_environment" "env" {
  name                       = "cae-${local.name}"
  location                   = azurerm_resource_group.rg.location
  resource_group_name        = azurerm_resource_group.rg.name
  log_analytics_workspace_id = azurerm_log_analytics_workspace.logs.id
  tags                       = var.tags
}

resource "azurerm_container_app_environment_storage" "work" {
  name                         = "work"
  container_app_environment_id = azurerm_container_app_environment.env.id
  account_name                 = azurerm_storage_account.data.name
  share_name                   = azurerm_storage_share.work.name
  access_key                   = azurerm_storage_account.data.primary_access_key
  access_mode                  = "ReadWrite"
}

# Docling converts PDFs, scans and HTML to text. Only apps in this environment can reach it.
resource "azurerm_container_app" "docling" {
  name                         = "docling"
  container_app_environment_id = azurerm_container_app_environment.env.id
  resource_group_name          = azurerm_resource_group.rg.name
  revision_mode                = "Single"
  tags                         = var.tags

  template {
    min_replicas = var.docling_always_on ? 1 : 0
    max_replicas = 1

    container {
      name   = "docling"
      image  = "quay.io/docling-project/docling-serve-cpu:v1.42.0"
      cpu    = 2
      memory = "4Gi"
    }
  }

  ingress {
    external_enabled = false
    target_port      = 5001
    transport        = "http"

    traffic_weight {
      latest_revision = true
      percentage      = 100
    }
  }
}

# The agent. Created on the second apply, once its image is in the registry.
resource "azurerm_container_app_job" "agent" {
  count                        = var.container_image == "" ? 0 : 1
  name                         = "job-${local.name}"
  location                     = azurerm_resource_group.rg.location
  resource_group_name          = azurerm_resource_group.rg.name
  container_app_environment_id = azurerm_container_app_environment.env.id
  replica_timeout_in_seconds   = 3600
  replica_retry_limit          = 0
  tags                         = var.tags

  manual_trigger_config {
    parallelism              = 1
    replica_completion_count = 1
  }

  identity {
    type         = "UserAssigned"
    identity_ids = [azurerm_user_assigned_identity.agent.id]
  }

  registry {
    server   = azurerm_container_registry.acr.login_server
    identity = azurerm_user_assigned_identity.agent.id
  }

  template {
    container {
      name   = "agent"
      image  = var.container_image
      cpu    = 0.5
      memory = "1Gi"
      args   = ["--foundry", "--batch", "/mnt/work/inbox"]

      env {
        name  = "FOUNDRY_ENDPOINT"
        value = local.foundry_endpoint
      }
      env {
        name  = "FOUNDRY_DEPLOYMENT"
        value = azurerm_cognitive_deployment.model.name
      }
      env {
        name  = "DOCLING_ENDPOINT"
        value = "https://${azurerm_container_app.docling.ingress[0].fqdn}"
      }
      env {
        name  = "AUDIT_FILE"
        value = "/mnt/work/audit.jsonl"
      }
      env {
        # Tells the sign-in which managed identity to use.
        name  = "AZURE_CLIENT_ID"
        value = azurerm_user_assigned_identity.agent.client_id
      }

      volume_mounts {
        name = "work"
        path = "/mnt/work"
      }
    }

    volume {
      name          = "work"
      storage_type  = "AzureFile"
      storage_name  = azurerm_container_app_environment_storage.work.name
      mount_options = "uid=1654,gid=1654,dir_mode=0770,file_mode=0660"
    }
  }

  depends_on = [azurerm_role_assignment.agent_pulls_image, azurerm_role_assignment.agent_uses_model]
}

locals {
  foundry_endpoint = "https://${azurerm_cognitive_account.foundry.custom_subdomain_name}.openai.azure.com/openai/v1/"
}
