using System.Text.RegularExpressions;

namespace InvoiceDecisioning.Domain;

/// <summary>
/// One text with gaps to fill in, for example "{currency} needs a person to confirm the exchange rate".
/// The code says which gaps exist. The wording comes from data/texts/finding-texts.json.
/// </summary>
public sealed partial class TextTemplate(string name, params string[] placeholders)
{
    private string? _text;

    public string Name { get; } = name;

    /// <summary>Checks the wording for this text, before anything uses it.</summary>
    public IEnumerable<string> FindProblems(IReadOnlyDictionary<string, string> texts)
    {
        if (!texts.TryGetValue(Name, out var text) || string.IsNullOrWhiteSpace(text))
        {
            yield return $"\"{Name}\" is missing or empty";
            yield break;
        }

        var allowed = placeholders.Length == 0 ? "none" : string.Join(", ", placeholders.Select(placeholder => $"{{{placeholder}}}"));
        foreach (Match match in Placeholder().Matches(text))
            if (!placeholders.Contains(match.Groups["name"].Value))
                yield return $"\"{Name}\" uses {match.Value}, but the allowed placeholders are: {allowed}";
    }

    public void Load(IReadOnlyDictionary<string, string> texts) => _text = texts[Name];

    /// <summary>
    /// Fills in the gaps, with the values in the same order as the placeholders. The text is read only
    /// once, so a value that itself looks like "{limit}" (a strange supplier name) stays as it is.
    /// </summary>
    public string Fill(params string?[] values)
    {
        var text = _text ?? throw new InvalidOperationException($"The text \"{Name}\" has not been loaded. Call FindingTexts.Load first.");
        return Placeholder().Replace(text, match => values[Array.IndexOf(placeholders, match.Groups["name"].Value)] ?? "");
    }

    [GeneratedRegex(@"\{(?<name>\w*)\}")]
    private static partial Regex Placeholder();
}
