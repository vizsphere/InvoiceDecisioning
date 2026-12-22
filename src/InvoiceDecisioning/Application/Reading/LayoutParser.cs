using System.Globalization;
using System.Text.RegularExpressions;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Reads documents with clear labels, such as "Total: 696.00", without any AI. It is used for clean
/// structured feeds, and as the second opinion that the AI model's reading is compared with.
/// It copies what is printed and never works out a missing value.
/// </summary>
public sealed partial class LayoutParser : IInvoiceReader
{
    public string Name => "layout parser";

    public Task<InvoiceDetails> ReadAsync(InvoiceDocument document, CancellationToken ct = default) =>
        Task.FromResult(Parse(document.Text));

    public static InvoiceDetails Parse(string text) => new()
    {
        Supplier = FindText(Supplier(), text),
        InvoiceNumber = FindText(InvoiceNumber(), text),
        InvoiceDate = FindText(InvoiceDate(), text),
        PoNumber = FindText(PoNumber(), text),
        CostCentre = FindText(CostCentre(), text),
        Category = FindText(Category(), text)?.ToLowerInvariant(),
        Currency = FindText(Currency(), text)?.ToUpperInvariant(),
        Subtotal = FindAmount(Subtotal(), text),
        Tax = FindAmount(Tax(), text),
        Total = FindAmount(Total(), text),
        LineItems = LineItemRow().Matches(text).Select(ToLineItem).ToList(),
    };

    private static string? FindText(Regex label, string text)
    {
        var match = label.Match(text);
        return match.Success ? match.Groups["value"].Value.Trim() : null;
    }

    private static decimal? FindAmount(Regex label, string text) =>
        FindText(label, text) is { } value ? ToNumber(value) : null;

    private static LineItem ToLineItem(Match row) => new(
        row.Groups["description"].Value.Trim(),
        ToNumber(row.Groups["quantity"].Value),
        ToNumber(row.Groups["unitPrice"].Value),
        ToNumber(row.Groups["amount"].Value));

    private static decimal ToNumber(string value) =>
        decimal.Parse(value.Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture);

    // ── The labels it looks for, one per field ──

    private const RegexOptions EachLine = RegexOptions.Multiline | RegexOptions.IgnoreCase;

    [GeneratedRegex(@"^\s*Supplier\s*:\s*(?<value>.+?)\s*$", EachLine)]
    private static partial Regex Supplier();

    [GeneratedRegex(@"^\s*Invoice\s*(?:No|Number)\.?\s*:\s*(?<value>\S+)", EachLine)]
    private static partial Regex InvoiceNumber();

    [GeneratedRegex(@"^\s*Invoice\s*Date\s*:\s*(?<value>\d{4}-\d{2}-\d{2})", EachLine)]
    private static partial Regex InvoiceDate();

    [GeneratedRegex(@"^\s*PO\s*(?:No|Number)\.?\s*:\s*(?<value>\S+)", EachLine)]
    private static partial Regex PoNumber();

    [GeneratedRegex(@"^\s*Cost\s*Cent(?:re|er)\s*:\s*(?<value>\S+)", EachLine)]
    private static partial Regex CostCentre();

    [GeneratedRegex(@"^\s*Category\s*:\s*(?<value>.+?)\s*$", EachLine)]
    private static partial Regex Category();

    [GeneratedRegex(@"^\s*Currency\s*:\s*(?<value>[A-Za-z]{3})\b", EachLine)]
    private static partial Regex Currency();

    [GeneratedRegex(@"^\s*Subtotal\s*:\s*[£€$]?\s*(?<value>[\d,]+\.\d{2})", EachLine)]
    private static partial Regex Subtotal();

    [GeneratedRegex(@"^\s*(?:VAT|Tax)[^:\n]*:\s*[£€$]?\s*(?<value>[\d,]+\.\d{2})", EachLine)]
    private static partial Regex Tax();

    [GeneratedRegex(@"^\s*Total\s*:\s*[£€$]?\s*(?<value>[\d,]+\.\d{2})", EachLine)]
    private static partial Regex Total();

    /// <summary>For example: "Printer paper, box of 5 reams    10    24.00    240.00".</summary>
    [GeneratedRegex(@"^(?<description>\S.*?)\s{2,}(?<quantity>\d+(?:\.\d+)?)\s+[£€$]?(?<unitPrice>[\d,]+\.\d{2})\s+[£€$]?(?<amount>[\d,]+\.\d{2})\s*$", RegexOptions.Multiline)]
    private static partial Regex LineItemRow();
}
