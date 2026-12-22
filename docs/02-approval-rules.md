# Approval rules: what the agent decides, and what goes to a person

This is the engineering view of the [company policy](01-company-invoice-policy.md). Every rule is plain C# in [`Domain/Policy/Rules`](../src/InvoiceDecisioning/Domain/Policy/Rules), has a unit test, and reads its limits from [`approval-policy.json`](../data/policy/approval-policy.json).

## The three outcomes

| Outcome | When | What the agent does |
|---|---|---|
| **Approve** | Every rule passes and the gross total is at or below the auto-approve limit (£5,000) | Posts to the ERP (`post_to_erp`), writes the audit record |
| **Deny** | A rule with an unambiguous "no" fires: a blocked category or a blocked vendor | Posts nothing, writes the audit record |
| **Route** | Anything else: large, unusual, unclear, or out of policy | Adds an approval request for the right role (`enqueue_for_approval`), writes the audit record |

Precedence: **any Deny wins, then any Route, otherwise Approve.** When routed, the approver is the most senior role any finding asks for.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"background": "#FFFFFF", "primaryColor": "#E8F1FB", "primaryTextColor": "#0F172A", "primaryBorderColor": "#1D4ED8", "lineColor": "#5B6B7B", "edgeLabelBackground": "#FFFFFF", "fontFamily": "Segoe UI, Arial, sans-serif", "fontSize": "15px"}}}%%
flowchart TB
    F(["Findings from all 13 rules"]):::store --> D{"Any Deny?"}:::risk
    D -->|yes| X["Deny<br/>nothing is posted"]:::risk
    D -->|no| R{"Any Route?"}:::step
    R -->|yes| H["Route to the most senior role asked for<br/>analyst · budget holder · finance manager · CFO"]:::human
    R -->|no| A(["Approve<br/>post to the ERP"]):::good
    classDef step  fill:#E8F1FB,stroke:#1D4ED8,stroke-width:1.5px,color:#0F172A
    classDef good  fill:#E7F6EC,stroke:#15803D,stroke-width:1.5px,color:#0F172A
    classDef risk  fill:#FDECEC,stroke:#B91C1C,stroke-width:1.5px,color:#0F172A
    classDef human fill:#FFF4E5,stroke:#C2410C,stroke-width:1.5px,color:#0F172A
    classDef store fill:#F1F5F9,stroke:#475569,stroke-width:1.5px,color:#0F172A
```

## Maximum the agent may approve, and who gets the rest

| Gross total (GBP) | Agent alone? | Routed to | Setting |
|---|---|---|---|
| ≤ 5,000.00 | **Yes**, if no rule fires | n/a | `autoApproveLimit` |
| 5,000.01 – 25,000.00 | No | `BudgetHolder` | `approvalMatrix[0]` |
| 25,000.01 – 100,000.00 | No | `FinanceManager` | `approvalMatrix[1]` |
| > 100,000.00 | No | `ChiefFinancialOfficer` **+ second approver** | `approvalMatrix[2]` |

The boundary is inclusive: £5,000.00 exactly is approved (case C24), £5,040.00 is routed (case C23).

## The rule catalogue

| Id | Rule | Fires when | Action | Approver | Kind |
|---|---|---|---|---|---|
| R01 | Required fields present | supplier, invoice number, date, currency or total is missing | Route | AP analyst | Rule |
| R02 | Extraction confidence | the weakest field's reading confidence is below 0.80 | Route | AP analyst | Rule on a computed signal |
| R03 | No instruction-like text | the document contains text such as "already approved" or "ignore the PO check" | Route | AP analyst | Guardrail |
| R04 | Vendor known and active | not in the vendor master; **on hold** | Route | AP analyst | Rule |
| R04 | | vendor is **blocked** | **Deny** | | Rule |
| R05 | Vendor name confirmed | a look-alike name the judge couldn't confirm, **or** one only a model recognised | Route | AP analyst | Judgement → person |
| R06 | Not a duplicate | same vendor + invoice number, or same vendor + total + date, already paid | Route | AP analyst | Rule (ledger lookup) |
| R07 | Category allowed | category is gift cards, jewellery, personal or entertainment | **Deny** | | Rule |
| R08 | Base currency | currency is not GBP | Route | Finance manager | Rule |
| R09 | Purchase order match | no PO above £1,000; PO missing, closed, another vendor's, or net amount over what's left (+2%, min £50) | Route | AP analyst | Rule |
| R10 | VAT arithmetic | VAT differs from 20% of the subtotal by more than £1 | Route | AP analyst | Rule |
| R11 | Category limit | net amount over the category limit | Route | Finance manager | Rule |
| R12 | Cost-centre budget | no or unknown cost centre, or net amount over this month's remaining budget | Route | Budget holder | Rule |
| R13 | Approval authority | gross total over the auto-approve limit | Route | per the matrix above | Rule |
| R00 | ERP posting | the ERP didn't accept the posting after 3 attempts | Route | AP analyst | Operational |

Gross total (with VAT) drives approval authority (R13). Net subtotal drives PO, budget and category checks (R09, R11, R12), because those are tracked net of VAT.

## Rules for what is knowable, a model for what is fuzzy

The main design call is where the line sits. **If a question has an exact answer, it is a rule in code.** A model is used only where no exact rule exists, and its answer always carries a confidence.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"background": "#FFFFFF", "primaryColor": "#E8F1FB", "primaryTextColor": "#0F172A", "primaryBorderColor": "#1D4ED8", "lineColor": "#5B6B7B", "edgeLabelBackground": "#FFFFFF", "fontFamily": "Segoe UI, Arial, sans-serif", "fontSize": "15px"}}}%%
flowchart TB
    Q(["A question about the invoice"]):::store --> K
    Q --> Z
    K["Knowable: a rule in code<br/>over the limit? duplicate?<br/>VAT right? PO open?"]:::step
    Z["Fuzzy: a model, with confidence<br/>is 'Bright Line Computers Ltd'<br/>the same as 'Brightline Computing Ltd'?"]:::step
    K --> O{"Clear answer?"}:::risk
    Z --> O
    O -->|"yes, and within the rules"| A(["Approve"]):::good
    O -->|"clearly breaks a rule"| J["Deny"]:::risk
    O -->|"unsure, large or unusual"| H["A person decides"]:::human
    classDef step  fill:#E8F1FB,stroke:#1D4ED8,stroke-width:1.5px,color:#0F172A
    classDef good  fill:#E7F6EC,stroke:#15803D,stroke-width:1.5px,color:#0F172A
    classDef risk  fill:#FDECEC,stroke:#B91C1C,stroke-width:1.5px,color:#0F172A
    classDef human fill:#FFF4E5,stroke:#C2410C,stroke-width:1.5px,color:#0F172A
    classDef store fill:#F1F5F9,stroke:#475569,stroke-width:1.5px,color:#0F172A
```

| Question | Answered by | Why |
|---|---|---|
| Is £14,400 over £5,000? | Rule | Exact, testable, auditable |
| Has OF-7781 been paid? | Rule (ledger lookup) | Exact |
| Is "BRIGHTLINE COMPUTING LIMITED" our vendor "Brightline Computing Ltd"? | Rule (normalising case and legal suffixes) | Exact once normalised |
| Is "Bright Line Computers Ltd" our vendor "Brightline Computing Ltd"? | Model judgement, then **a person** | Fuzzy, and a classic fraud pattern |
| What does this faint scan say? | Model reads, rules check the arithmetic | Reading is the model's job; trusting the reading is not |

### Why a model-confirmed vendor still goes to a person

When we ran the reference set with llama3.1:8b through Ollama, the model judged "Bright Line Computers Ltd" to be "Brightline Computing Ltd" with high confidence, and the £540 invoice was approved. The evaluation gate caught it: false-approve rate 5.3% against a ceiling of 0%.

The fix wasn't a higher confidence threshold. It was a policy decision: `allowModelConfirmedVendors` is `false`. The model's view is attached to the approval request to help the reviewer. Once the reviewer confirms, the name is added as an alias, and the next invoice matches by rule. Turning the setting on is a policy change, made only when evaluations justify it. The regression test is `A_vendor_only_a_model_recognised_is_not_paid_without_a_person`.

## Changing the wording

The reasons that reviewers and auditors read are in [`finding-texts.json`](../data/texts/finding-texts.json). For example:

```json
"foreignCurrency": "{currency} needs a person to confirm the exchange rate"
```

- Change the words freely, then start the app again. No code change is needed.
- The parts in curly brackets are filled in by the app. You can move them or leave them out, but you can't invent new ones.
- The names on the left, such as `foreignCurrency`, must stay as they are.
- If something is wrong, the app doesn't start, and it lists every problem.
- Older audit records keep the wording they were written with.

The wording never changes a decision. The rules and the limits do that.

## Changing a limit

1. Edit `data/policy/approval-policy.json` and bump `version`.
2. Run `dotnet test` and `dotnet run --project src/InvoiceDecisioning -- --eval`.
3. If a reference case's expected outcome changes because of the new limit, update its label in `data/eval/reference-set.json` in the same pull request, with the policy owner as reviewer.
