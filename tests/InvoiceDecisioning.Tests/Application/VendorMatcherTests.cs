using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

public class VendorMatcherTests
{
    private const string LookAlike = "Bright Line Computers Ltd";   // the real vendor is Brightline Computing Ltd

    private static Task<VendorMatch> MatchAsync(string name, bool judgeSaysSame = false, double judgeConfidence = 0) =>
        new VendorMatcher(TestData.Records(), new FixedJudge(judgeSaysSame, judgeConfidence), TestData.Policy()).MatchAsync(name);

    [Theory]
    [InlineData("BRIGHTLINE COMPUTING LIMITED", "V001")]     // capitals and "Limited"
    [InlineData("Brightline Computing", "V001")]             // a known alias
    [InlineData("Tailspin Print & Marketing Ltd", "V005")]   // "&" instead of "and"
    public async Task The_same_name_written_differently_is_an_exact_match(string printed, string vendorId)
    {
        var match = await MatchAsync(printed);
        Assert.Equal(VendorMatchKind.Exact, match.Kind);
        Assert.Equal(vendorId, match.Vendor?.Id);
    }

    [Fact]
    public async Task A_look_alike_the_judge_rejects_is_not_confirmed()
    {
        var match = await MatchAsync(LookAlike);
        Assert.Equal(VendorMatchKind.LookAlike, match.Kind);
        Assert.Null(match.Vendor);
        Assert.Equal("V001", match.Candidate?.Id);
    }

    [Fact]
    public async Task A_confident_judge_can_recognise_a_look_alike()
    {
        var match = await MatchAsync(LookAlike, judgeSaysSame: true, judgeConfidence: 0.95);
        Assert.Equal(VendorMatchKind.JudgedByModel, match.Kind);
        Assert.Equal("V001", match.Vendor?.Id);
    }

    [Fact]
    public async Task An_unsure_judge_does_not_confirm_a_look_alike() =>
        Assert.Null((await MatchAsync(LookAlike, judgeSaysSame: true, judgeConfidence: 0.70)).Vendor);

    [Fact]
    public async Task A_name_like_no_other_is_unknown() =>
        Assert.Equal(VendorMatchKind.Unknown, (await MatchAsync("Globex Supplies Ltd")).Kind);
}
