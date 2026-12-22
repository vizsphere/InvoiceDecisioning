namespace InvoiceDecisioning.Domain;

/// <summary>An invoice that has already been paid. The date is the invoice date, or empty if unknown.</summary>
public sealed record PaidInvoice(string VendorId, string InvoiceNumber, decimal Total, string Date);
