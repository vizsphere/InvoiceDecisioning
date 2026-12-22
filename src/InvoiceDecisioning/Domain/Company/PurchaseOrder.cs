namespace InvoiceDecisioning.Domain;

/// <summary>An agreed order with a vendor. Each approved invoice uses up part of it.</summary>
public sealed class PurchaseOrder(string number, string vendorId, decimal amount, decimal invoicedSoFar, string status, string costCentre)
{
    public string Number { get; } = number;
    public string VendorId { get; } = vendorId;
    public decimal Amount { get; } = amount;
    public decimal InvoicedSoFar { get; private set; } = invoicedSoFar;
    public string Status { get; } = status;
    public string CostCentre { get; } = costCentre;

    public bool IsOpen => Status.Equals("Open", StringComparison.OrdinalIgnoreCase);
    public decimal Remaining => Amount - InvoicedSoFar;

    public void AddInvoice(decimal net) => InvoicedSoFar += net;
}
