namespace InvoiceDecisioning.Domain;

public enum VendorStatus { Active, OnHold, Blocked }

public sealed record Vendor(string Id, string Name, IReadOnlyList<string> Aliases, VendorStatus Status, string? Note = null);

/// <summary>How a printed supplier name was matched to the vendor list.</summary>
public enum VendorMatchKind
{
    /// <summary>No supplier name was printed.</summary>
    Missing,
    /// <summary>Nothing similar is on the vendor list.</summary>
    Unknown,
    /// <summary>Similar to a vendor, but not confirmed.</summary>
    LookAlike,
    /// <summary>Similar to a vendor, and the AI model believes they are the same company.</summary>
    JudgedByModel,
    /// <summary>The vendor's own name, or one of its known aliases.</summary>
    Exact,
}

/// <summary>The matched vendor. An unconfirmed look-alike has a Candidate but no Vendor.</summary>
public sealed record VendorMatch(VendorMatchKind Kind, Vendor? Vendor, Vendor? Candidate, double Confidence, string Note)
{
    public static readonly VendorMatch None = new(VendorMatchKind.Missing, null, null, 0, StepTexts.NoSupplierName);
}
