using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;
using InvoiceDecisioning.Infrastructure;

namespace InvoiceDecisioning.Tests;

/// <summary>The real policy, records and sample invoices, plus a clean invoice to start each rule test from.</summary>
internal static class TestData
{
    public static readonly DataFiles Files = new(Path.Combine(AppContext.BaseDirectory, "data"));

    static TestData() => FindingTexts.Load(Files.LoadFindingTexts());

    public static ApprovalPolicy Policy() => Files.LoadPolicy();
    public static CompanyRecords Records() => new(Files.LoadCompanyRecords());
    public static InvoiceDocument Document(string name) => InvoiceDocument.FromText(name, File.ReadAllText(Path.Combine(Files.DocumentsFolder, name + ".txt")));
    public static Vendor Vendor(string id) => Records().Vendors.Single(vendor => vendor.Id == id);

    /// <summary>A £600 invoice that passes every rule.</summary>
    public static readonly InvoiceDetails Clean = new()
    {
        Supplier = "Oakfield Office Supplies Ltd", InvoiceNumber = "OF-9000", InvoiceDate = "2026-12-10",
        PoNumber = "PO-4501", CostCentre = "CC-400", Category = "office supplies", Currency = "GBP",
        Subtotal = 500m, Tax = 100m, Total = 600m,
        LineItems = [new LineItem("Paper", 10, 50m, 500m)],
    };

    /// <summary>The same invoice with another net amount, and the VAT and total to match.</summary>
    public static InvoiceDetails WithNet(this InvoiceDetails details, decimal net)
    {
        var tax = Math.Round(net * 0.2m, 2);
        return details with { Subtotal = net, Tax = tax, Total = net + tax, LineItems = [new LineItem("Item", 1, net, net)] };
    }

    /// <summary>An invoice that has been read and matched, and is ready for the rules.</summary>
    public static Invoice ReadyInvoice(InvoiceDetails? details = null, VendorMatch? vendor = null, DuplicateCheck? duplicate = null, string[]? suspiciousText = null)
    {
        details ??= Clean;
        vendor ??= new VendorMatch(VendorMatchKind.Exact, Vendor("V002"), null, 1, "");

        var fullTrust = new ReadingConfidence(new Dictionary<string, double> { ["total"] = 1.0 }, []);
        var records = Records();

        var invoice = new Invoice(new InvoiceDocument("test", "", DocumentSource.Pdf));
        invoice.FlagSuspiciousText(suspiciousText ?? []);
        invoice.RecordReading(details, fullTrust, "test");
        invoice.RecordMatch(new CompanyMatch(vendor, records.FindPurchaseOrder(details.PoNumber),
            records.FindBudget(details.CostCentre), duplicate ?? DuplicateCheck.Clear));
        return invoice;
    }

    public static Invoice ApprovedInvoice(InvoiceDetails? details = null)
    {
        var invoice = ReadyInvoice(details);
        invoice.Decide(Outcome.From([]));
        return invoice;
    }

    public static Invoice InvoiceForPerson()
    {
        var invoice = ReadyInvoice();
        invoice.Decide(Outcome.From([new Finding("R00", "Test", "test", RuleAction.Route, ApproverRole.BudgetHolder)]));
        return invoice;
    }
}
