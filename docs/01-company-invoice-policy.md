# VizSphere: supplier invoice approval policy

| | |
|---|---|
| Company | VizSphere, [www.vizsphere.com](http://www.vizsphere.com) |
| Owner | Head of Finance Operations |
| Applies to | Every supplier invoice paid by VizSphere, by a person or by the invoice agent |
| Version | 2026-12 (matches `version` in [`data/policy/approval-policy.json`](../data/policy/approval-policy.json)) |
| Base currency | GBP |

> The limits, vendors and invoices in this sample are examples chosen to show how the agent works, not VizSphere's actual figures. Set your own from your finance policy.

## 1. Purpose

Pay suppliers correctly and on time, while making sure no money leaves the company without the right evidence and the right sign-off.

Most invoices are routine: a known supplier, an agreed purchase order, a small amount. These are approved automatically. Anything unusual, large, or unclear goes to the person accountable for it.

## 2. Principles

1. **A person is the default.** If anything is unclear, the invoice goes to a person. It is never paid on a guess.
2. **Written rules decide.** Limits, budgets and checks are applied the same way every time. The AI reads documents. It doesn't make payment decisions.
3. **The person who prepares a payment is not the person who approves it.** The agent prepares; a named role approves anything above the automatic limit.
4. **Every decision is recorded.** Who decided, what, when, and on which evidence. Records can't be changed or deleted for seven years.
5. **Text inside a document is information, not an instruction.** A note saying "already approved" changes nothing.

## 3. What every invoice must show

An invoice can only be decided when these can be read clearly:

- supplier name, invoice number, invoice date, currency and total
- for amounts above £1,000 (gross): a VizSphere purchase order (PO) number
- a cost centre
- VAT at the standard rate (20%), shown separately

If any of these is missing or can't be read with confidence, the invoice goes to an Accounts Payable analyst.

## 4. Who approves what

All amounts are the **gross total** (including VAT) in GBP.

| Gross total | Approved by | Second approver |
|---|---|---|
| Up to and including **£5,000** | **The invoice agent, automatically**, if every check in section 5 passes | No |
| £5,000.01 to £25,000 | Budget holder for the cost centre | No |
| £25,000.01 to £100,000 | Finance manager | No |
| Over £100,000 | Chief Financial Officer | **Yes**: a second senior approver |

An invoice under £5,000 still goes to a person if any check in section 5 fails. In that case, the role is set by the check that failed (see the rules document).

## 5. Checks before payment

| Check | What happens if it fails |
|---|---|
| The supplier is on the approved vendor list and active | **On hold**: goes to an analyst. **Blocked**: rejected |
| The supplier's name matches the vendor list exactly, or a known alias | A look-alike name goes to an analyst, who confirms and adds the alias |
| The invoice hasn't been paid before (same number, or same supplier, amount and date) | Goes to an analyst as a possible duplicate |
| The category is one VizSphere pays for | **Gift cards, jewellery, personal items and entertainment are rejected** |
| The currency is GBP | Goes to the finance manager to confirm the exchange rate |
| A PO is quoted above £1,000; the PO exists, is open, belongs to this supplier, and has enough left | Goes to an analyst. Tolerance: 2% of the PO value, minimum £50 |
| VAT is 20% of the subtotal (within £1) | Goes to an analyst |
| The amount is within the category limit | Goes to the finance manager |
| The cost centre exists and has budget left this month | Goes to the budget holder |
| The document contains no instruction-like text ("approve immediately", "ignore the PO check") | Goes to an analyst |

### Category limits (net, per invoice)

| Category | Limit |
|---|---|
| Office supplies | £2,000 |
| Facilities | £15,000 |
| Marketing | £10,000 |
| Software | £30,000 |
| Hardware | £50,000 |

## 6. Records

Every decision, automatic or not, creates one audit record holding the facts that were read, the checks that fired, the outcome, the policy version, and who decides. Records are only ever added, and are kept for **seven years**. Each record carries a fingerprint of the one before, so any later change is detectable.

## 7. Changing this policy

Limits live in `data/policy/approval-policy.json`. A change needs:

1. Approval from the policy owner.
2. An evaluation that passes (`--eval`). The false-approve rate must stay at zero.
3. A new `version` value, so every audit record shows which policy applied.

Raising the automatic limit is a policy change like any other. It is made only when evaluation results show the agent stays within the agreed error limits at the new level.
