using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

/// <summary>The wording can be changed by hand, so mistakes must be found before an invoice is decided.</summary>
public class FindingTextsTests
{
    private static Dictionary<string, string> CurrentTexts() => new(TestData.Files.LoadFindingTexts());

    [Fact]
    public void The_texts_we_ship_have_no_problems() => Assert.Empty(FindingTexts.FindProblems(CurrentTexts()));

    [Fact]
    public void A_missing_text_is_found()
    {
        var texts = CurrentTexts();
        texts.Remove("overBudget");
        Assert.Contains("overBudget", Assert.Single(FindingTexts.FindProblems(texts)));
    }

    [Fact]
    public void A_misspelled_placeholder_is_found()
    {
        var texts = CurrentTexts();
        texts["foreignCurrency"] = "{curency} needs a person";

        var problem = Assert.Single(FindingTexts.FindProblems(texts));
        Assert.Contains("{curency}", problem);
        Assert.Contains("{currency}", problem);   // the message says what is allowed
    }

    [Fact]
    public void A_misspelled_name_is_found()
    {
        var texts = CurrentTexts();
        texts["overBugdet"] = "text";
        Assert.Contains("overBugdet", Assert.Single(FindingTexts.FindProblems(texts)));
    }

    [Fact]
    public void Every_problem_is_reported_at_once()
    {
        var texts = CurrentTexts();
        texts.Remove("overBudget");
        texts["foreignCurrency"] = "";

        var error = Assert.Throws<InvalidDataException>(() => FindingTexts.Load(texts));
        Assert.Contains("overBudget", error.Message);
        Assert.Contains("foreignCurrency", error.Message);
    }

    [Fact]
    public void New_wording_can_use_the_values_in_any_order()
    {
        var template = new TextTemplate("test", "amount", "limit");
        template.Load(new Dictionary<string, string> { ["test"] = "The limit is {limit}, but this is {amount}." });
        Assert.Equal("The limit is £100, but this is £250.", template.Fill("£250", "£100"));
    }

    [Fact]
    public void A_supplier_name_that_looks_like_a_placeholder_is_printed_as_it_is()
    {
        var template = new TextTemplate("test", "supplier", "limit");
        template.Load(new Dictionary<string, string> { ["test"] = "{supplier} is over {limit}" });
        Assert.Equal("{limit} Ltd is over £100", template.Fill("{limit} Ltd", "£100"));
    }
}
