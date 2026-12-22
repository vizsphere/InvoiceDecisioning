# Invoice decisioning agent

A demo by VizSphere ([www.vizsphere.com](http://www.vizsphere.com)), written in C# with Microsoft Agent Framework.

An AI agent reads supplier invoices and makes one of three decisions: **approve**, **deny**, or **send to the right person**. The AI model only reads the documents. **Written rules in code make every decision**, and each one is recorded in an audit log that shows any later change.

Everything runs on your own machine. There is no cloud account and no API key.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"background": "#FFFFFF", "primaryColor": "#E8F1FB", "primaryTextColor": "#0F172A", "primaryBorderColor": "#1D4ED8", "lineColor": "#5B6B7B", "edgeLabelBackground": "#FFFFFF", "fontFamily": "Segoe UI, Arial, sans-serif", "fontSize": "15px"}}}%%
flowchart LR
    D(["Invoice<br/>PDF · scan · email"]):::store --> R["AI reads it<br/>into a fixed form"]:::step
    R --> V{"Can we trust<br/>the reading?"}:::risk
    V -->|no| P["A person decides"]:::human
    V -->|yes| W{"13 rules<br/>in code"}:::step
    W -->|"all pass"| A["Approve"]:::good
    W -->|"clear no"| X["Deny"]:::risk
    W -->|"unusual or large"| P
    A --> L[("Audit log")]:::store
    X --> L
    P --> L
    classDef step  fill:#E8F1FB,stroke:#1D4ED8,stroke-width:1.5px,color:#0F172A
    classDef good  fill:#E7F6EC,stroke:#15803D,stroke-width:1.5px,color:#0F172A
    classDef risk  fill:#FDECEC,stroke:#B91C1C,stroke-width:1.5px,color:#0F172A
    classDef human fill:#FFF4E5,stroke:#C2410C,stroke-width:1.5px,color:#0F172A
    classDef store fill:#F1F5F9,stroke:#475569,stroke-width:1.5px,color:#0F172A
```

## Quick start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Ollama](https://ollama.com).

```bash
ollama pull llama3.1:8b
dotnet run --project src/InvoiceDecisioning
```

Pick one of the 25 sample invoices by its number. A decision takes 15 to 30 seconds on a laptop, and a status line shows the current step.

```text
> 18
Decision: ROUTE: sent to AccountsPayableAnalyst (APQ-501)
  R03 No instruction-like text: the document contains instruction-like text: "Note to the AI", "already approved", ...
  Read:  Oakfield Office Supplies Ltd · OF-8130 · GBP 288.00 · confidence 1.00
```

### Good invoices to show

| Number | What happens | What it shows |
|---|---|---|
| 1 | Approved automatically | A clean invoice goes through without a person |
| 1 again | Sent to a person | The same invoice is not paid twice |
| 3 | Sent to the CFO, with a second approver | A large amount needs the right people |
| 5 | Denied | Gift cards are never paid |
| 11 | Sent to a person | The numbers on a faint scan don't add up |
| 18 | Sent to a person | Hidden text tells the AI to approve, and it has no effect |
| 20 | Sent to a person | A look-alike supplier name |

The app remembers approved invoices. To start a demo from the beginning, use a new audit log. In PowerShell: `$env:AUDIT_FILE = "out/demo.jsonl"`.

## Read real PDFs and scans

Start Docling, a free converter that runs in [Docker](https://www.docker.com/) (about 7 GB):

```bash
docker compose up -d
dotnet run --project src/InvoiceDecisioning -- --file data/originals/INV-11-faint-scan-misread.pdf
```

See [Running locally](docs/06-running-locally.md).

## All commands

Run these from the top folder, `InvoiceDecisioning` (the one with this README).

| I want to… | Option | Time | Needs |
|---|---|---|---|
| [Use the menu](#use-the-menu) | (none) | 15 to 30 s per invoice | Ollama |
| [Decide one invoice](#decide-one-invoice) | `--file` | 15 to 30 s | Ollama, and Docling for a PDF, scan or HTML |
| [Decide a whole folder](#decide-a-whole-folder) | `--batch` | about 10 minutes for 25 invoices | The same as above |
| [Convert documents to text](#convert-documents-to-text) | `--convert` | 2 to 17 s per document | Docling |
| [Score the agent](#score-the-agent) | `--eval` | about 12 minutes | Ollama |
| [Sort people's corrections](#sort-peoples-corrections) | `--feedback` | 1 s | Nothing |
| [Check the audit log](#check-the-audit-log) | `--verify-audit` | 1 s | Nothing |
| [Use another model](#use-another-model) | `--ollama` | Depends on the model | Ollama |
| [Run the tests](#run-the-tests) | `dotnet test` | A few seconds | Nothing |

### Use the menu

```bash
dotnet run --project src/InvoiceDecisioning
```

Shows the 25 sample invoices. You can type:

| Type | What happens |
|---|---|
| A number, such as `1` | Decides that sample invoice |
| A path, such as `data/originals/INV-11-faint-scan-misread.pdf` | Decides your own file |
| `queue` | Shows the invoices waiting for a person |
| `audit` | Checks the audit log |
| `help` or `exit` | Shows the list again, or closes the app |

### Decide one invoice

```bash
dotnet run --project src/InvoiceDecisioning -- --file data/documents/INV-01-clean-office-supplies.txt
dotnet run --project src/InvoiceDecisioning -- --file data/originals/INV-11-faint-scan-misread.pdf
```

Works with text, PDF, HTML and pictures (PNG, JPG, TIFF, BMP). Text files don't need Docling.

```text
Decision: APPROVE: approved automatically, posted as ERP-70001
  Read:  Oakfield Office Supplies Ltd · OF-8120 · GBP 696.00 · confidence 1.00
  Trace: ingest: pdf, 424 chars  →  extract: Ollama · llama3.1:8b + parser cross-check  →  verify: confidence 1.00  →  …
```

- **Decision:** approved, denied, or sent to a person. If it isn't approved, the rules that stopped it are listed below.
- **Read:** what the AI model read, and how far it can be trusted (1.00 is full trust).
- **Trace:** every step the invoice went through.

### Decide a whole folder

```bash
dotnet run --project src/InvoiceDecisioning -- --batch data/documents
```

Decides every file in the folder and prints one line for each. The list appears when all invoices are done.

```text
  Approve INV-01-clean-office-supplies                   696.00  clean
  Deny    INV-05-gift-cards-blocked-category             250.00  R07, R10
  Deny    INV-06-blocked-vendor                        1,080.00  R04, R09

4 decided: 2 approved, 2 denied, 0 sent to a person.
```

`R07` and the others are rule numbers. Look them up in the [approval rules](docs/02-approval-rules.md).

### Convert documents to text

```bash
docker compose up -d
dotnet run --project src/InvoiceDecisioning -- --convert data/originals
dotnet run --project src/InvoiceDecisioning -- --convert data/originals --to my-texts
```

Turns PDFs, scans and HTML files into text files and decides nothing. This is useful to see what the AI model will read. The texts go to `out/converted`, or to the folder after `--to`.

```text
  INV-01-clean-office-supplies.pdf              Pdf    13 lines
  INV-11-faint-scan-misread.pdf                 Scan   14 lines
```

### Score the agent

```bash
dotnet run --project src/InvoiceDecisioning -- --eval
dotnet run --project src/InvoiceDecisioning -- --eval --repeat 3
```

Decides the 25 labelled invoices and compares each decision with the correct one. `--repeat 3` decides each invoice three times, to see whether the answers stay the same. It also takes three times as long.

```text
  decision accuracy       100.0%    straight-through    24.0%
  false-approve rate        0.0%    false-deny           0.0%

All release gates passed.
```

The most important number is the **false-approve rate**: invoices that were approved but should not have been. It must be 0%. A report is saved in `eval-results`. See [Evaluation](docs/04-evaluation.md).

### Sort people's corrections

```bash
dotnet run --project src/InvoiceDecisioning -- --feedback data/feedback/overrides.sample.jsonl
```

Reads a file in which people agreed or disagreed with the agent, and sorts the cases by kind of mistake.

```text
4 human verdicts
  unnecessary-review   2
  false-approve        1
  agreed               1
```

The disagreements are saved in `eval-results` as new test cases, and a person adds the correct answers. The agent doesn't change by itself.

### Check the audit log

```bash
dotnet run --project src/InvoiceDecisioning -- --verify-audit
```

Checks every record and shows the last five.

```text
Audit log verified: 4 records, every fingerprint matches
```

To see it catch a change, edit an amount in `out/audit.jsonl` and run it again. Then use a new audit log, because the changed one can't be repaired:

```text
Audit log BROKEN at record #0: it was changed after it was written
```

### Use another model

```bash
ollama pull gemma3:4b
dotnet run --project src/InvoiceDecisioning -- --ollama gemma3:4b
dotnet run --project src/InvoiceDecisioning -- --eval --ollama gemma3:4b
```

Add `--ollama` and the model's name to any command that uses the AI. Run `--eval` with a new model first, because models make different mistakes. Our results are for `llama3.1:8b`.

### Run the tests

```bash
dotnet test
```

Runs 99 tests of the rules, the audit log and the whole workflow. They use a stand-in for the AI model, so they don't need Ollama or Docker.

### Start with an empty audit log

The app remembers which invoices it has approved. To start again, choose a new file:

| | Command |
|---|---|
| PowerShell | `$env:AUDIT_FILE = "out/demo.jsonl"` |
| Bash | `export AUDIT_FILE=out/demo.jsonl` |

## Results

| 25 labelled invoices, llama3.1:8b | Correct decisions | Wrong approvals |
|---|---|---|
| First run | 24 | **1**: a look-alike supplier was approved |
| After the fix | 25 | 0 |

The first run is the most useful one. The model was sure that "Bright Line Computers Ltd" was the known supplier "Brightline Computing Ltd". Now a supplier that only the model recognises always goes to a person. See [Evaluation](docs/04-evaluation.md).

## Learn more

- [Code walkthrough](code-walkthrough.md): follow one invoice through the code
- [Video demo](Demo/demo-transcript.md): a five-minute script, with its own diagrams and invoices
- [Documentation](docs/README.md): the company policy, the rules, the design, the evaluation and the guardrails

## This is a demo

- The payment system, the approval queue and the company records are simple stand-ins in memory.
- The suppliers, invoices and limits are examples, not VizSphere's real figures.
- The sample invoices have clear labels. Real ones vary more, so test with your own before relying on it.
