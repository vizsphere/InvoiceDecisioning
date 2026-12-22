using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

public class EvaluationTests
{
    [Fact]
    public async Task The_reference_set_passes_every_gate_with_a_perfect_reader()
    {
        var app = await TestApp.StartAsync();
        var evaluation = await app.Get<AgentEvaluator>().EvaluateAsync(TestData.Files.LoadReferenceSet());

        Assert.Empty(TestData.Files.LoadReleaseGates().FindFailures(evaluation.Metrics));
        Assert.Equal(0, evaluation.Metrics.FalseApproveRate);
    }

    [Fact]
    public void The_two_kinds_of_mistake_are_counted_separately()
    {
        CaseResult[] results =
        [
            Case(expected: Decision.Deny, actual: Decision.Approve),      // a wrong approval
            Case(expected: Decision.Route, actual: Decision.Route),
            Case(expected: Decision.Approve, actual: Decision.Route),     // an unnecessary review
            Case(expected: Decision.Approve, actual: Decision.Approve),
        ];
        var metrics = Metrics.Calculate(results, auditChainValid: true);

        Assert.Equal(0.5, metrics.FalseApproveRate);        // 1 of the 2 that should not be approved
        Assert.Equal(0.5, metrics.UnnecessaryReviewRate);   // 1 of the 2 that should be approved
        Assert.Equal(0.5, metrics.DecisionAccuracy);
    }

    [Fact]
    public void One_wrong_approval_fails_the_release()
    {
        var metrics = Metrics.Calculate([Case(expected: Decision.Deny, actual: Decision.Approve)], auditChainValid: true);
        var onlyWrongApprovalsMatter = new ReleaseGates(0, 1, 1, 0, 0, 0, false);
        Assert.Contains(onlyWrongApprovalsMatter.FindFailures(metrics), failure => failure.Contains("false-approve"));
    }

    private static CaseResult Case(Decision expected, Decision actual) => new(
        new ReferenceCase("X", "x.txt", ["test"], new ExpectedOutcome(expected, null, null, [], new Dictionary<string, System.Text.Json.JsonElement>())),
        [new DecisionResult("x", actual, ApproverRole.None, false, [], InvoiceDetails.Empty, 1, null, null, null, new AuditStamp(0, "hash"), [], 1)]);
}
