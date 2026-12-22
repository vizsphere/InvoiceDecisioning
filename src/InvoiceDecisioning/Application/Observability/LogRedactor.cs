using System.Text.RegularExpressions;

namespace InvoiceDecisioning.Application;

/// <summary>Hides bank details and email addresses before anything is logged.</summary>
public static partial class LogRedactor
{
    public static string Redact(string text)
    {
        text = Iban().Replace(text, "[iban]");
        text = SortCode().Replace(text, "[sort-code]");
        text = AccountNumber().Replace(text, "[account]");
        return Email().Replace(text, "[email]");
    }

    [GeneratedRegex(@"\b[A-Z]{2}\d{2}[A-Z0-9]{11,30}\b")]
    private static partial Regex Iban();

    [GeneratedRegex(@"\b\d{2}-\d{2}-\d{2}\b")]
    private static partial Regex SortCode();

    [GeneratedRegex(@"\b\d{8}\b")]
    private static partial Regex AccountNumber();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex Email();
}
