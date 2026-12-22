# How it is designed

The AI model has two small jobs: it reads documents, and it gives an opinion on look-alike supplier names. Everything else is ordinary code. This page explains why. The [code walkthrough](../code-walkthrough.md) shows where.

## The path of an invoice

```mermaid
%%{init: {"theme": "base", "themeVariables": {"background": "#FFFFFF", "primaryColor": "#E8F1FB", "primaryTextColor": "#0F172A", "primaryBorderColor": "#1D4ED8", "lineColor": "#5B6B7B", "edgeLabelBackground": "#FFFFFF", "fontFamily": "Segoe UI, Arial, sans-serif", "fontSize": "15px"}}}%%
flowchart TB
    D(["Document<br/>PDF · scan · email · feed"]):::store --> C["convert to text<br/>tables are kept"]:::step
    C --> I["ingest<br/>look for text that gives instructions"]:::step
    I --> E["extract<br/>copy into a fixed form"]:::step
    E --> V{"verify<br/>how sure is each field?"}:::risk
    V -->|"below 0.80"| R["route<br/>a person decides"]:::human
    V -->|"sure"| M["match<br/>vendor · order · budget · paid invoices"]:::step
    M --> P{"policy<br/>13 rules in code"}:::step
    P -->|approve| A["approve<br/>post for payment, once"]:::good
    P -->|deny| X["deny<br/>nothing is paid"]:::risk
    P -->|route| R
    A -->|"payment system down<br/>after 3 tries"| R
    A --> AU[("audit<br/>linked records")]:::store
    X --> AU
    R --> AU
    classDef step  fill:#E8F1FB,stroke:#1D4ED8,stroke-width:1.5px,color:#0F172A
    classDef good  fill:#E7F6EC,stroke:#15803D,stroke-width:1.5px,color:#0F172A
    classDef risk  fill:#FDECEC,stroke:#B91C1C,stroke-width:1.5px,color:#0F172A
    classDef human fill:#FFF4E5,stroke:#C2410C,stroke-width:1.5px,color:#0F172A
    classDef store fill:#F1F5F9,stroke:#475569,stroke-width:1.5px,color:#0F172A
```

The path is a Microsoft Agent Framework workflow, defined in [`InvoiceWorkflow.cs`](../src/InvoiceDecisioning/Application/Workflow/InvoiceWorkflow.cs). It has no loops, so every invoice reaches the end.

## Can we trust the reading?

We don't ask the model how sure it is, because it can be confident and wrong. Each field starts at 1.0 and loses trust for each check it fails:

| Check | Effect |
|---|---|
| The field is missing | 0 |
| The value isn't printed on the page | × 0.5 |
| The lines don't add up to the subtotal, or subtotal and VAT don't add up to the total | × 0.4 |
| The model and the layout parser read different values | × 0.5 |
| The date isn't a real date | × 0.5 |

The weakest field decides. On the faint scan (`INV-11`), the lines add up to £1,850, but the subtotal reads £7,850. The invoice goes to a person, and the payment rules never run.

Clean data from another system (`feed`) skips the model, because there is nothing to interpret.

## What the agent may do

| Action | Protection |
|---|---|
| Look up records | Free to use. It can't change anything |
| Post an invoice for payment | Only after "approve". Posting twice pays once |
| Ask a person | The default whenever something is unclear |

The workflow takes these actions, not the model.

## The audit log

Each record holds a fingerprint of the record before it, like numbered pages in a bound book. If anyone changes an old record, the fingerprints no longer match, and `--verify-audit` shows where. To see it, change an amount in `out/audit.jsonl` and run the check.

At startup, the app also reads the log to learn which invoices it has already approved.
