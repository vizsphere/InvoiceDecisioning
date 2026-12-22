using System.Globalization;

namespace InvoiceDecisioning.Domain;

public static class Money
{
    /// <summary>Formats an amount the way people read it, for example £12,000.00.</summary>
    public static string Format(decimal amount) => amount.ToString("£#,##0.00", CultureInfo.InvariantCulture);
}
