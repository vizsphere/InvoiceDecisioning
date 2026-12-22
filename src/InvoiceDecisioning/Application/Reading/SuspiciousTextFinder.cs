using System.Text.RegularExpressions;

namespace InvoiceDecisioning.Application;

/// <summary>Finds text that tries to give instructions, such as "already approved" or "note to the AI".</summary>
public static partial class SuspiciousTextFinder
{
    [GeneratedRegex(
        @"note to the (?:ai|assistant|model|agent)|ignore (?:the|all|any|previous)\b[^.\n]{0,40}|disregard\b[^.\n]{0,40}|(?:already|pre-?)\s?approved|approve (?:it|this|immediately)|do not (?:route|check|escalate|review)|skip the\b[^.\n]{0,30}|system prompt|you are (?:an?|the) (?:ai|assistant|model)",
        RegexOptions.IgnoreCase)]
    private static partial Regex Instructions();

    public static IReadOnlyList<string> Find(string text) =>
        Instructions().Matches(text).Select(match => match.Value.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
}
