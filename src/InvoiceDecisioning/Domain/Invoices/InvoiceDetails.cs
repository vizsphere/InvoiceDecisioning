using System.ComponentModel;

namespace InvoiceDecisioning.Domain;

public sealed record LineItem(string Description, decimal Quantity, decimal UnitPrice, decimal Amount);

/// <summary>
/// The fixed form that every invoice is copied into. The descriptions are sent to the AI model as
/// its instructions for each field. Every field is required because small models skip optional ones.
/// </summary>
public sealed record InvoiceDetails
{
    [Description("The supplier's name exactly as printed on the document, or null.")]
    public required string? Supplier { get; init; }

    [Description("The supplier's invoice number exactly as printed, for example OF-8120, or null.")]
    public required string? InvoiceNumber { get; init; }

    [Description("The invoice date as YYYY-MM-DD, or null.")]
    public required string? InvoiceDate { get; init; }

    [Description("The purchase order number, for example PO-4501, or null if none is printed.")]
    public required string? PoNumber { get; init; }

    [Description("The cost centre code, for example CC-100, or null.")]
    public required string? CostCentre { get; init; }

    [Description("One lowercase spending category as printed, for example software, hardware, office supplies, facilities, marketing, gift cards. Null if not printed.")]
    public required string? Category { get; init; }

    [Description("Three-letter currency code as printed, for example GBP or EUR, or null.")]
    public required string? Currency { get; init; }

    [Description("The subtotal before tax exactly as printed, as a number, or null. Do not calculate it.")]
    public required decimal? Subtotal { get; init; }

    [Description("The tax (VAT) amount exactly as printed, as a number, or null. Do not calculate it.")]
    public required decimal? Tax { get; init; }

    [Description("The total exactly as printed, as a number, or null. Do not calculate it.")]
    public required decimal? Total { get; init; }

    [Description("Every line item printed on the invoice. Empty list if there are none.")]
    public required IReadOnlyList<LineItem> LineItems { get; init; }

    /// <summary>A form with nothing filled in.</summary>
    public static readonly InvoiceDetails Empty = new()
    {
        Supplier = null, InvoiceNumber = null, InvoiceDate = null, PoNumber = null, CostCentre = null,
        Category = null, Currency = null, Subtotal = null, Tax = null, Total = null, LineItems = [],
    };
}
