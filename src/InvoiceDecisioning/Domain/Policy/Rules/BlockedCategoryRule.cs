namespace InvoiceDecisioning.Domain;

public sealed class BlockedCategoryRule() : ApprovalRule("R07", FindingTexts.BlockedCategoryRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var category = invoice.Details.Category;
        if (category is not null && policy.BlockedCategories.Contains(category, StringComparer.OrdinalIgnoreCase))
            yield return Reject(FindingTexts.CategoryBlocked(category));
    }
}
