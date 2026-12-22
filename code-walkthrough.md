# Code walkthrough

This guide explains how the code is organised, and what the data folder and the tests do.

## 1. The big picture

The code has four folders. Each has one kind of responsibility.

| Folder | Question it answers | Examples |
|---|---|---|
| [`Domain`](src/InvoiceDecisioning/Domain) | What are the business rules? | An invoice, a budget, the 13 approval rules |
| [`Application`](src/InvoiceDecisioning/Application) | What can the program do? | Decide an invoice, score the agent, check the audit log |
| [`Infrastructure`](src/InvoiceDecisioning/Infrastructure) | How do we reach the outside world? | Ollama, Docling, files, the finance system |
| [`ConsoleApp`](src/InvoiceDecisioning/ConsoleApp) | What does the user see? | The menu and the printed results |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"background": "#FFFFFF", "primaryColor": "#E8F1FB", "primaryTextColor": "#0F172A", "primaryBorderColor": "#1D4ED8", "lineColor": "#5B6B7B", "edgeLabelBackground": "#FFFFFF", "fontFamily": "Segoe UI, Arial, sans-serif", "fontSize": "15px"}}}%%
flowchart LR
    UI["ConsoleApp<br/>screens"]:::human -->|calls| APP["Application<br/>decide, evaluate, check"]:::step
    APP -->|uses| DOM["Domain<br/>invoice and rules"]:::good
    INF["Infrastructure<br/>Ollama · Docling · files"]:::store -->|provides what it needs| APP
    INF -->|uses| DOM
    classDef step  fill:#E8F1FB,stroke:#1D4ED8,stroke-width:1.5px,color:#0F172A
    classDef good  fill:#E7F6EC,stroke:#15803D,stroke-width:1.5px,color:#0F172A
    classDef human fill:#FFF4E5,stroke:#C2410C,stroke-width:1.5px,color:#0F172A
    classDef store fill:#F1F5F9,stroke:#475569,stroke-width:1.5px,color:#0F172A
```

The arrows never point away from the domain. So the business rules can be read and tested without knowing anything about AI or files.

The evaluation and feedback screens also use [`Infrastructure`](src/InvoiceDecisioning/Infrastructure), to load and save their files.

[`Program.cs`](src/InvoiceDecisioning/Program.cs) connects the parts and starts the right screen. [`ServiceSetup.cs`](src/InvoiceDecisioning/Infrastructure/Setup/ServiceSetup.cs) lists which class is behind each interface.

## 2. Follow one invoice

You press `1` in the menu. This is what happens to the £696 invoice for paper and toner:

```mermaid
%%{init: {"theme": "base", "themeVariables": {"background": "#FFFFFF", "primaryColor": "#E8F1FB", "primaryTextColor": "#0F172A", "primaryBorderColor": "#1D4ED8", "lineColor": "#5B6B7B", "edgeLabelBackground": "#FFFFFF", "fontFamily": "Segoe UI, Arial, sans-serif", "fontSize": "15px"}}}%%
flowchart TB
    S["InteractiveScreen<br/>you pick an invoice"]:::human --> D["InvoiceDecider<br/>creates the Invoice"]:::step
    D --> W["InvoiceWorkflow<br/>ingest → extract → verify → match<br/>→ policy → approve, deny or route → audit"]:::step
    W --> L["Update the metrics<br/>and write the log"]:::store
    L --> R(["DecisionResult<br/>back to the screen"]):::human
    classDef step  fill:#E8F1FB,stroke:#1D4ED8,stroke-width:1.5px,color:#0F172A
    classDef good  fill:#E7F6EC,stroke:#15803D,stroke-width:1.5px,color:#0F172A
    classDef human fill:#FFF4E5,stroke:#C2410C,stroke-width:1.5px,color:#0F172A
    classDef store fill:#F1F5F9,stroke:#475569,stroke-width:1.5px,color:#0F172A
```

[`InvoiceDecider`](src/InvoiceDecisioning/Application/Deciding/InvoiceDecider.cs) is the main class, and it is only a few lines long. If the invoice is a PDF, a scan or a web page, [`DocumentImporter`](src/InvoiceDecisioning/Application/Converting/DocumentImporter.cs) turns it into text first. Inside the workflow, each step is a small class in its own file, in [`Application/Workflow/Steps`](src/InvoiceDecisioning/Application/Workflow/Steps):

| Step | What it does with this invoice |
|---|---|
| [`IngestStep`](src/InvoiceDecisioning/Application/Workflow/Steps/IngestStep.cs) | Looks for text that tries to give instructions. None found |
| [`ExtractStep`](src/InvoiceDecisioning/Application/Workflow/Steps/ExtractStep.cs) | The AI model copies the details into a form. The parser reads the page too, as a second opinion |
| [`VerifyStep`](src/InvoiceDecisioning/Application/Workflow/Steps/VerifyStep.cs) | £240 + £340 = £580, and £580 + £116 VAT = £696. The reading can be trusted |
| [`MatchStep`](src/InvoiceDecisioning/Application/Workflow/Steps/MatchStep.cs) | Finds the vendor, order PO-4501 and the budget. The invoice hasn't been paid before |
| [`PolicyStep`](src/InvoiceDecisioning/Application/Workflow/Steps/PolicyStep.cs) | Runs the 13 rules. None of them finds a problem |
| [`ApproveStep`](src/InvoiceDecisioning/Application/Workflow/Steps/ApproveStep.cs) | Posts the invoice for payment, once |
| [`AuditStep`](src/InvoiceDecisioning/Application/Workflow/Steps/AuditStep.cs) | Writes the decision to the audit log |

Other invoices use [`DenyStep`](src/InvoiceDecisioning/Application/Workflow/Steps/DenyStep.cs) or [`RouteStep`](src/InvoiceDecisioning/Application/Workflow/Steps/RouteStep.cs) instead of [`ApproveStep`](src/InvoiceDecisioning/Application/Workflow/Steps/ApproveStep.cs). An invoice that can't be read well goes from [`VerifyStep`](src/InvoiceDecisioning/Application/Workflow/Steps/VerifyStep.cs) straight to [`RouteStep`](src/InvoiceDecisioning/Application/Workflow/Steps/RouteStep.cs), so the payment rules never run on numbers we don't trust.

## 3. Where to find things

### Domain

| File or folder | What it holds |
|---|---|
| [`Invoices/Invoice.cs`](src/InvoiceDecisioning/Domain/Invoices/Invoice.cs) | One invoice and everything we learn about it. It refuses unsafe changes, such as posting an invoice that isn't approved |
| [`Invoices/InvoiceDetails.cs`](src/InvoiceDecisioning/Domain/Invoices/InvoiceDetails.cs) | The form that the AI model fills in |
| [`Invoices/Outcome.cs`](src/InvoiceDecisioning/Domain/Invoices/Outcome.cs) | The decision, and how findings lead to it: any "deny" wins, any other finding goes to a person, and no findings means approve |
| [`Company/`](src/InvoiceDecisioning/Domain/Company) | Vendors, purchase orders, budgets and paid invoices |
| [`Policy/ApprovalPolicy.cs`](src/InvoiceDecisioning/Domain/Policy/ApprovalPolicy.cs) | The limits |
| [`Policy/RuleBook.cs`](src/InvoiceDecisioning/Domain/Policy/RuleBook.cs) | The list of rules, in order |
| [`Policy/Rules/`](src/InvoiceDecisioning/Domain/Policy/Rules) | The 13 rules, one file each |
| [`Texts/FindingTexts.cs`](src/InvoiceDecisioning/Domain/Texts/FindingTexts.cs) | Why an invoice was stopped. Each reason has a name here, and its wording is in [`data/texts/finding-texts.json`](data/texts/finding-texts.json) |
| [`Texts/StepTexts.cs`](src/InvoiceDecisioning/Domain/Texts/StepTexts.cs) | The wording of what happened: the trace, the status line and the final decision |

A rule is short enough to read at a glance:

```csharp
public sealed class CurrencyRule() : ApprovalRule("R08", FindingTexts.CurrencyRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var currency = invoice.Details.Currency;
        if (currency is not null && !currency.Equals(policy.BaseCurrency, StringComparison.OrdinalIgnoreCase))
            yield return SendToPerson(FindingTexts.ForeignCurrency(currency), ApproverRole.FinanceManager);
    }
}
```

### Application

| Folder | What it holds |
|---|---|
| [`Deciding/`](src/InvoiceDecisioning/Application/Deciding) | [`InvoiceDecider`](src/InvoiceDecisioning/Application/Deciding/InvoiceDecider.cs) for one invoice, and [`BatchDecider`](src/InvoiceDecisioning/Application/Deciding/BatchDecider.cs) for a whole folder |
| [`Workflow/`](src/InvoiceDecisioning/Application/Workflow) | The path an invoice takes, and its steps |
| [`Converting/`](src/InvoiceDecisioning/Application/Converting) | Turning PDFs, scans and web pages into text |
| [`Reading/`](src/InvoiceDecisioning/Application/Reading) | The parser, the choice of reader, the confidence checks, the search for suspicious text |
| [`Matching/`](src/InvoiceDecisioning/Application/Matching) | Finding the vendor behind a printed name |
| [`Evaluation/`](src/InvoiceDecisioning/Application/Evaluation) | Scoring the agent, and the pass marks for a release |
| [`Feedback/`](src/InvoiceDecisioning/Application/Feedback) | Sorting people's corrections |
| [`Observability/`](src/InvoiceDecisioning/Application/Observability) | The metrics, the log line for each decision, and the smart log filter |
| [`Interfaces/`](src/InvoiceDecisioning/Application/Interfaces) | What the application needs from the outside world |

### Infrastructure

| Folder | What it holds |
|---|---|
| [`Ai/`](src/InvoiceDecisioning/Infrastructure/Ai) | The connection to Ollama, and the instructions for the model |
| [`Converting/`](src/InvoiceDecisioning/Infrastructure/Converting) | The connection to Docling |
| [`Audit/`](src/InvoiceDecisioning/Infrastructure/Audit) | The audit log, and the file it is kept in |
| [`Finance/`](src/InvoiceDecisioning/Infrastructure/Finance) | Stand-ins for the company records, the payment system and the approval queue |
| [`Files/`](src/InvoiceDecisioning/Infrastructure/Files) | Loading data files and documents, and writing evaluation reports |
| [`Observability/`](src/InvoiceDecisioning/Infrastructure/Observability) | Writing the log file |
| [`Setup/`](src/InvoiceDecisioning/Infrastructure/Setup) | The settings, and the list that connects interfaces to classes |

### Where the AI is used

Only two classes ask the model anything about an invoice: [`ModelInvoiceReader`](src/InvoiceDecisioning/Infrastructure/Ai/ModelInvoiceReader.cs) reads it, and [`ModelVendorJudge`](src/InvoiceDecisioning/Infrastructure/Ai/ModelVendorJudge.cs) gives an opinion on a look-alike supplier name. Neither can approve anything.

## 4. The data folder

The build copies this folder next to the program, so after changing a file, start the app again with `dotnet run`.

| File | What it holds |
|---|---|
| [`policy/approval-policy.json`](data/policy/approval-policy.json) | The limits: £5,000 automatic approval, who approves larger amounts, category limits, blocked categories |
| [`texts/finding-texts.json`](data/texts/finding-texts.json) | The wording of every reason that a reviewer or auditor reads |
| [`reference/reference-data.json`](data/reference/reference-data.json) | The company's records: 7 vendors, 6 purchase orders, 4 budgets, 2 invoices already paid |
| [`documents/INV-01 … INV-25`](data/documents) | 25 sample invoices as text, one situation each |
| [`originals/`](data/originals) | The same invoices as PDF, scan and HTML. See [Running locally](docs/06-running-locally.md) |
| [`eval/reference-set.json`](data/eval/reference-set.json) | The correct answer for each sample invoice |
| [`eval/gates.json`](data/eval/gates.json) | The pass marks for a release, such as zero wrong approvals |
| [`feedback/overrides.sample.jsonl`](data/feedback/overrides.sample.jsonl) | Four examples of a person's verdict on the agent's decision |

| Expected result | Invoices | What they show |
|---|---|---|
| **Approve** | 01, 02, 19, 22, 24, 25 | Clean invoices, including a supplier name in capitals (19), a structured feed (22) and exactly £5,000 (24) |
| **Deny** | 05, 06 | A blocked category (gift cards) and a blocked vendor |
| **Send to a person** | 03, 04, 23 | Over the automatic limit |
| | 07, 08, 20 | Vendor on hold, unknown, or a look-alike name |
| | 09, 10 | Possible duplicates |
| | 11, 21 | Can't be read reliably: a faint scan and a vague email |
| | 12 to 17 | Euro currency, order problems, budget exceeded, wrong VAT |
| | 18 | Hidden text telling the AI to approve it |

### What is kept after the app closes

| Kept on disk | Lost when the app closes |
|---|---|
| The audit log: `out/audit.jsonl`, including which invoices were approved | Budget and order amounts used up |
| Decision logs: `out/logs/decisions.jsonl` | The approval queue |
| Evaluation reports: `eval-results/` | |

At startup, the app reads the audit log and treats every invoice it approved earlier as paid. So a repeated invoice is caught as a duplicate even after a restart.

If you want to try the sample invoices from a clean start, point `AUDIT_FILE` at a new file, for example `out/audit-demo.jsonl`.

> **Limits of this sample:** the finance system and the approval queue are in-memory stand-ins. After a restart, budget and order amounts go back to the values in [`reference-data.json`](data/reference/reference-data.json), and the app doesn't know which invoices a person approved. Replace the classes in [`Infrastructure/Finance`](src/InvoiceDecisioning/Infrastructure/Finance) before paying real invoices.

## 5. The tests

```bash
dotnet test InvoiceDecisioning.sln
```

There are 99 tests, and they finish in seconds. They don't need Ollama or Docker, because [`TestApp`](tests/InvoiceDecisioning.Tests/TestApp.cs) starts the real application with two stand-ins for the AI: [`PerfectReader`](tests/InvoiceDecisioning.Tests/TestApp.cs) returns exactly what is printed, and [`FixedJudge`](tests/InvoiceDecisioning.Tests/TestApp.cs) always gives the same answer.

| Test file | Tests | What it proves |
|---|---|---|
| [`Domain/RuleBookTests`](tests/InvoiceDecisioning.Tests/Domain/RuleBookTests.cs) | 22 | Each approval rule reacts when it should, and the right person is chosen |
| [`Domain/InvoiceTests`](tests/InvoiceDecisioning.Tests/Domain/InvoiceTests.cs) | 8 | An invoice refuses unsafe changes |
| [`Domain/FindingTextsTests`](tests/InvoiceDecisioning.Tests/Domain/FindingTextsTests.cs) | 7 | Mistakes in the wording file are found before an invoice is decided |
| [`Application/ConvertingTests`](tests/InvoiceDecisioning.Tests/Application/ConvertingTests.cs) | 14 | PDFs and scans give exactly the expected text, and unreadable files go to a person |
| [`Application/ReadingTests`](tests/InvoiceDecisioning.Tests/Application/ReadingTests.cs) | 13 | Fields are read correctly, and doubtful values aren't trusted |
| [`Application/VendorMatcherTests`](tests/InvoiceDecisioning.Tests/Application/VendorMatcherTests.cs) | 7 | Real names match, and unsure look-alikes don't |
| [`Application/InvoiceDeciderTests`](tests/InvoiceDecisioning.Tests/Application/InvoiceDeciderTests.cs) | 9 | Whole invoices take the right path, including duplicates after a restart |
| [`Application/EvaluationTests`](tests/InvoiceDecisioning.Tests/Application/EvaluationTests.cs) | 3 | Wrong approvals are counted separately, and a single one fails the release |
| [`Application/SmartLogFilterTests`](tests/InvoiceDecisioning.Tests/Application/SmartLogFilterTests.cs) | 6 | Problems are always logged, and private details are hidden |
| [`Application/FeedbackTests`](tests/InvoiceDecisioning.Tests/Application/FeedbackTests.cs) | 1 | People's corrections are sorted into the right kinds |
| [`Infrastructure/AuditLogTests`](tests/InvoiceDecisioning.Tests/Infrastructure/AuditLogTests.cs) | 5 | Changes to old records are detected, and older logs stay valid |
| [`Infrastructure/FinanceSystemTests`](tests/InvoiceDecisioning.Tests/Infrastructure/FinanceSystemTests.cs) | 4 | Only approved invoices are posted, and posting twice pays once |

Most rule tests start with a clean invoice, change one thing, and check which rule reacts:

```csharp
[Fact]
public void A_foreign_currency_goes_to_a_person() => AssertRule("R08", Review(Clean with { Currency = "EUR" }));
```

### Tests and evaluation answer different questions

| | `dotnet test` | `--eval` |
|---|---|---|
| Question | Is our code correct? | Does this model read well enough? |
| Model | Stand-ins | Real: Ollama |
| Time | Seconds | About 12 minutes with llama3.1:8b on our laptop |
| When | Every change | When changing the model or its instructions |

If the tests pass and `--eval` fails, the likely cause is the model rather than the rules.

## 6. Common changes

| To do this | Change this |
|---|---|
| Change a limit | [`data/policy/approval-policy.json`](data/policy/approval-policy.json), including `version`. Update the expected answers if needed |
| Change the wording of a reason | [`finding-texts.json`](data/texts/finding-texts.json), then start the app again. No code change is needed |
| Change the wording of a trace line | [`StepTexts.cs`](src/InvoiceDecisioning/Domain/Texts/StepTexts.cs) |
| Add a supplier or alias | [`data/reference/reference-data.json`](data/reference/reference-data.json) |
| Add a rule | A new class in [`Domain/Policy/Rules`](src/InvoiceDecisioning/Domain/Policy/Rules), its texts in [`finding-texts.json`](data/texts/finding-texts.json) and [`FindingTexts`](src/InvoiceDecisioning/Domain/Texts/FindingTexts.cs), and one line in [`RuleBook`](src/InvoiceDecisioning/Domain/Policy/RuleBook.cs). Add a test and a row in [the rules document](docs/02-approval-rules.md) |
| Do something after each decision, such as sending an email | [`InvoiceDecider`](src/InvoiceDecisioning/Application/Deciding/InvoiceDecider.cs), after the log line |
| Add a new command | A class in [`Application`](src/InvoiceDecisioning/Application), one line in [`ServiceSetup`](src/InvoiceDecisioning/Infrastructure/Setup/ServiceSetup.cs), a screen, and a line in [`Program.cs`](src/InvoiceDecisioning/Program.cs) |
| Connect a real finance system | New classes for [`ICompanyRecords`](src/InvoiceDecisioning/Application/Interfaces/CompanyInterfaces.cs), [`IPaymentSystem`](src/InvoiceDecisioning/Application/Interfaces/CompanyInterfaces.cs) and [`IApprovalQueue`](src/InvoiceDecisioning/Application/Interfaces/CompanyInterfaces.cs), registered in [`ServiceSetup`](src/InvoiceDecisioning/Infrastructure/Setup/ServiceSetup.cs) |
| Use another local model | `--ollama <model>`, then run `--eval` with that model |

## 7. Suggested reading order

1. [`data/documents/INV-01-clean-office-supplies.txt`](data/documents/INV-01-clean-office-supplies.txt): what comes in
2. [`Application/Deciding/InvoiceDecider.cs`](src/InvoiceDecisioning/Application/Deciding/InvoiceDecider.cs): the main class
3. [`Application/Workflow/InvoiceWorkflow.cs`](src/InvoiceDecisioning/Application/Workflow/InvoiceWorkflow.cs), and a few files in [`Steps`](src/InvoiceDecisioning/Application/Workflow/Steps): the path an invoice takes
4. [`Domain/Policy/RuleBook.cs`](src/InvoiceDecisioning/Domain/Policy/RuleBook.cs), and one or two files in [`Rules`](src/InvoiceDecisioning/Domain/Policy/Rules): how a decision is made
5. [`Infrastructure/Setup/ServiceSetup.cs`](src/InvoiceDecisioning/Infrastructure/Setup/ServiceSetup.cs): how it all fits together
