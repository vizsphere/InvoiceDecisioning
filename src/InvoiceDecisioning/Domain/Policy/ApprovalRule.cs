namespace InvoiceDecisioning.Domain;

/// <summary>
/// One rule of the approval policy. Each rule is its own small class, so a new rule can be added
/// without changing the existing ones. A rule returns a finding for each problem, or nothing.
/// </summary>
public abstract class ApprovalRule(string id, string name)
{
    public string Id { get; } = id;
    public string Name { get; } = name;

    public abstract IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy);

    protected Finding SendToPerson(string message, ApproverRole approver = ApproverRole.AccountsPayableAnalyst) =>
        new(Id, Name, message, RuleAction.Route, approver);

    protected Finding Reject(string message) =>
        new(Id, Name, message, RuleAction.Deny, ApproverRole.None);
}
