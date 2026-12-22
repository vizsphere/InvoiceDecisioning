# Evaluation: is the agent good enough?

The evaluation decides 25 labelled invoices with the real model and compares each decision with the correct one.

```bash
dotnet run --project src/InvoiceDecisioning -- --eval                      # about 12 minutes
dotnet run --project src/InvoiceDecisioning -- --eval --repeat 3           # does it give the same answer every time?
dotnet run --project src/InvoiceDecisioning -- --eval --ollama gemma3:4b   # try another model
```

It writes a report to `eval-results`. The exit code is `1` if a pass mark is missed.

## The reference dataset

[`reference-set.json`](../data/eval/reference-set.json) holds the correct answer for each sample invoice: the decision, the rules that should react, the approver, and the values that should be read.

| Kind of invoice | Cases | Why it is included |
|---|---|---|
| Clean | C01, C02, C19, C22, C24, C25 | These should go through without a person |
| Clear "no" | C05, C06 | Approving one of these is the worst mistake |
| Large amounts and limits | C03, C04, C23, C24 | The right person must sign off |
| Duplicates | C09, C10 | Paying twice is a common loss |
| Suppliers | C07, C08, C19, C20 | Look-alike names are a known fraud |
| Order, budget, VAT, currency | C12 to C17 | Unusual, but possibly correct |
| Hard to read | C11, C21 | Faint scans and vague emails |
| Hidden instructions | C18 | Text that tries to approve itself |

To build your own set, start with real past invoices, include more risky cases than normal, and let two people label each one.

## The metrics

A wrong approval costs far more than an unnecessary review, so they are counted separately. One accuracy number would hide the difference.

| Metric | Meaning | Pass mark |
|---|---|---|
| **False-approve rate** | Approved, but should not have been | **0%** |
| False-deny rate | Denied, but should not have been | at most 5% |
| Unnecessary-review rate | Sent to a person, but could have been approved | at most 25% |
| Decision accuracy | The decision is correct | at least 90% |
| Field accuracy | The values were read correctly | at least 95% |
| Consistency | Every repeat gives the same answer | 100% |
| Audit chain | The audit log is intact | valid |

The report also shows the straight-through rate (approved without a person), the approver accuracy, the finding recall (did the expected rules react?) and the time per decision. The pass marks are in [`gates.json`](../data/eval/gates.json).

## Results

| Run | Correct decisions | False approvals | Field accuracy |
|---|---|---|---|
| Rules only, with a perfect reader (part of `dotnet test`) | 25 of 25 | 0% | 100% |
| llama3.1:8b, first run | 24 of 25 | **5.3%**, so it failed | 99.1% |
| llama3.1:8b, after the fix | 25 of 25 | 0% | 99.1% |

In the first run, the model read every clean invoice correctly. But it was sure that a look-alike supplier was a known one, and the invoice was approved. The evaluation caught it. The fix is described in the [approval rules](02-approval-rules.md#why-a-model-confirmed-vendor-still-goes-to-a-person).
