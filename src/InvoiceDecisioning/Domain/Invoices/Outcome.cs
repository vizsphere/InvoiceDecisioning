namespace InvoiceDecisioning.Domain;

public enum Decision { Approve, Deny, Route }

/// <summary>Who signs off an invoice, from the most junior role to the most senior.</summary>
public enum ApproverRole { None, AccountsPayableAnalyst, BudgetHolder, FinanceManager, ChiefFinancialOfficer }

/// <summary>What a finding asks for: send the invoice to a person, or reject it.</summary>
public enum RuleAction { Route, Deny }

/// <summary>One problem found by a rule. The reviewer and the auditor both read these.</summary>
public sealed record Finding(
    string RuleId,
    string Rule,
    string Message,
    RuleAction Action,
    ApproverRole Approver = ApproverRole.AccountsPayableAnalyst,
    bool NeedsSecondApprover = false);

/// <summary>The decision for one invoice, with the findings behind it.</summary>
public sealed record Outcome(Decision Decision, ApproverRole Approver, bool SecondApprover, IReadOnlyList<Finding> Findings)
{
    /// <summary>Any "deny" wins. Otherwise any finding goes to a person. No findings means approve.</summary>
    public static Outcome From(IReadOnlyList<Finding> findings)
    {
        if (findings.Count == 0)
            return new Outcome(Decision.Approve, ApproverRole.None, false, findings);

        if (findings.Any(finding => finding.Action == RuleAction.Deny))
            return new Outcome(Decision.Deny, ApproverRole.None, false, findings);

        var mostSenior = findings.Max(finding => finding.Approver);
        var secondApprover = findings.Any(finding => finding.NeedsSecondApprover);
        return new Outcome(Decision.Route, mostSenior, secondApprover, findings);
    }
}
