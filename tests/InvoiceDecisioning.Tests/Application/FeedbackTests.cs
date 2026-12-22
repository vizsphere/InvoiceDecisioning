using InvoiceDecisioning.Application;
using InvoiceDecisioning.Infrastructure;

namespace InvoiceDecisioning.Tests;

public class FeedbackTests
{
    [Fact]
    public void Verdicts_are_sorted_by_the_kind_of_mistake()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "feedback", "overrides.sample.jsonl");
        var summary = FeedbackSummary.From(DataFiles.LoadVerdicts(path));

        Assert.Equal(4, summary.Total);
        Assert.Equal(1, summary.ByKind["false-approve"]);
        Assert.Equal(2, summary.ByKind["unnecessary-review"]);
        Assert.Equal(3, summary.Disagreements.Count);
    }
}
