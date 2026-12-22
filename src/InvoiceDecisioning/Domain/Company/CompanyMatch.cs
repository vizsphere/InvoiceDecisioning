namespace InvoiceDecisioning.Domain;

/// <summary>What the company's own records say about one invoice.</summary>
public sealed record CompanyMatch(VendorMatch Vendor, PurchaseOrder? PurchaseOrder, Budget? Budget, DuplicateCheck Duplicate)
{
    public static readonly CompanyMatch None = new(VendorMatch.None, null, null, DuplicateCheck.Clear);
}

/// <summary>Whether this invoice, or one very like it, has already been paid.</summary>
public sealed record DuplicateCheck(bool IsDuplicate, string? Detail)
{
    public static readonly DuplicateCheck Clear = new(false, null);
}
