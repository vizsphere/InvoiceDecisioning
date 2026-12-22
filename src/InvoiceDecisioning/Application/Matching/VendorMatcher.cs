using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Finds the vendor behind a printed supplier name. An exact name or alias is matched by a simple
/// comparison. The AI model is asked only about a name that looks similar but isn't the same.
/// </summary>
public sealed class VendorMatcher(ICompanyRecords records, IVendorJudge judge, ApprovalPolicy policy)
{
    private const double LooksSimilar = 0.6;

    public async Task<VendorMatch> MatchAsync(string? printedName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(printedName)) return VendorMatch.None;

        return FindExact(printedName)
            ?? await JudgeLookAlikeAsync(printedName, ct)
            ?? new VendorMatch(VendorMatchKind.Unknown, null, null, 0, StepTexts.VendorNotFound);
    }

    private VendorMatch? FindExact(string printedName)
    {
        var name = VendorName.Normalise(printedName);
        foreach (var vendor in records.Vendors)
        {
            if (VendorName.Normalise(vendor.Name) == name)
                return new VendorMatch(VendorMatchKind.Exact, vendor, null, 1, StepTexts.FoundByName(vendor));
            if (vendor.Aliases.Any(alias => VendorName.Normalise(alias) == name))
                return new VendorMatch(VendorMatchKind.Exact, vendor, null, 1, StepTexts.FoundByAlias(vendor));
        }
        return null;
    }

    private async Task<VendorMatch?> JudgeLookAlikeAsync(string printedName, CancellationToken ct)
    {
        var closest = records.Vendors.MaxBy(vendor => VendorName.Similarity(printedName, vendor.Name));
        if (closest is null || VendorName.Similarity(printedName, closest.Name) < LooksSimilar) return null;

        var opinion = await judge.JudgeAsync(printedName, closest, ct);
        var sure = opinion.SameCompany && opinion.Confidence >= policy.VendorMatchConfidenceFloor;

        return sure
            ? new VendorMatch(VendorMatchKind.JudgedByModel, closest, closest, opinion.Confidence,
                StepTexts.JudgedSame(closest, opinion.Confidence, opinion.Reason))
            : new VendorMatch(VendorMatchKind.LookAlike, null, closest, opinion.Confidence,
                StepTexts.NotConfirmed(closest, opinion.Confidence, opinion.Reason));
    }
}
