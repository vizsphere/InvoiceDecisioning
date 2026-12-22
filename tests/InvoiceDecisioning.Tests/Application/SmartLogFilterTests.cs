using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

public class SmartLogFilterTests
{
    private static SmartLogFilter Filter(double sampleRate = 0) =>
        new(new SmartLogOptions { ApprovalSampleRate = sampleRate }, TestData.Policy());

    private static DecisionResult Approval(string id = "a", decimal total = 500, double confidence = 1.0) =>
        new(id, Decision.Approve, ApproverRole.None, false, [], TestData.Clean with { Total = total }, confidence,
            "V002", null, null, new AuditStamp(0, "hash"), [], 1);

    private static DecisionResult Problem(string vendor = "V002") => Approval() with
    {
        Decision = Decision.Route,
        VendorId = vendor,
        Findings = [new Finding("R09", "Purchase order match", "missing", RuleAction.Route)],
    };

    [Fact]
    public void Problems_are_always_logged() => Assert.Equal(LogChoice.Write, Filter().Judge(Problem()).Choice);

    [Fact]
    public void Only_a_sample_of_routine_approvals_is_logged()
    {
        var filter = Filter(sampleRate: 0.10);
        for (var i = 0; i < 1000; i++) filter.Judge(Approval($"doc-{i}"));
        Assert.InRange(filter.Written, 60, 140);   // about 10%
    }

    [Fact]
    public void Approvals_near_the_limit_or_with_some_doubt_are_always_logged()
    {
        Assert.Equal(LogChoice.Write, Filter().Judge(Approval(total: 4900)).Choice);
        Assert.Equal(LogChoice.Write, Filter().Judge(Approval(confidence: 0.9)).Choice);
    }

    [Fact]
    public void The_same_document_is_always_in_or_always_out_of_the_sample() =>
        Assert.Equal(SmartLogFilter.InSample("OF-8120", 0.1), SmartLogFilter.InSample("OF-8120", 0.1));

    [Fact]
    public void The_same_problem_again_is_only_counted()
    {
        var filter = Filter();
        Assert.Equal(LogChoice.Write, filter.Judge(Problem()).Choice);
        Assert.Equal(LogChoice.Fold, filter.Judge(Problem()).Choice);
        Assert.Equal(LogChoice.Write, filter.Judge(Problem(vendor: "V004")).Choice);
    }

    [Fact]
    public void Bank_details_and_emails_are_hidden()
    {
        var text = LogRedactor.Redact("pay GB29NWBK60161331926819 or 20-00-00 12345678, ask ap@vizsphere.com");
        Assert.Equal("pay [iban] or [sort-code] [account], ask [email]", text);
    }
}
