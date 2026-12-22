namespace InvoiceDecisioning.Domain;

public sealed class PurchaseOrderRule() : ApprovalRule("R09", FindingTexts.PurchaseOrderRule)
{
    public override IEnumerable<Finding> Check(Invoice invoice, ApprovalPolicy policy)
    {
        var details = invoice.Details;
        var order = invoice.Match.PurchaseOrder;

        if (string.IsNullOrWhiteSpace(details.PoNumber))
        {
            if (details.Total > policy.PurchaseOrderRequiredAbove)
                yield return SendToPerson(FindingTexts.OrderRequired(policy.PurchaseOrderRequiredAbove));
        }
        else if (order is null)
        {
            yield return SendToPerson(FindingTexts.OrderNotFound(details.PoNumber));
        }
        else if (!order.IsOpen)
        {
            yield return SendToPerson(FindingTexts.OrderNotOpen(order));
        }
        else
        {
            var vendor = invoice.Match.Vendor.Vendor;
            if (vendor is not null && order.VendorId != vendor.Id)
                yield return SendToPerson(FindingTexts.OrderOfAnotherVendor(order));

            var tolerance = Math.Max(order.Amount * policy.PurchaseOrderTolerancePercent / 100m, policy.PurchaseOrderToleranceMinimum);
            if (details.Subtotal is { } net && net > order.Remaining + tolerance)
                yield return SendToPerson(FindingTexts.OrderExceeded(net, order, tolerance));
        }
    }
}
