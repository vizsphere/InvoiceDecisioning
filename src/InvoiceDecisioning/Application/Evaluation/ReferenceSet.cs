using System.Text.Json;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>The labelled invoices that the agent is scored against (data/eval/reference-set.json).</summary>
public sealed record ReferenceSet(string Name, string Version, IReadOnlyList<ReferenceCase> Cases);

public sealed record ReferenceCase(string Id, string Document, IReadOnlyList<string> Tags, ExpectedOutcome Expected);

/// <summary>The correct answer: the decision, the rules that must fire, and the values that must be read.</summary>
public sealed record ExpectedOutcome(
    Decision Decision,
    ApproverRole? ApproverRole,
    bool? SecondApprover,
    IReadOnlyList<string> Findings,
    IReadOnlyDictionary<string, JsonElement> Fields);
