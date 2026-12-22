using System.Text.RegularExpressions;

namespace InvoiceDecisioning.Domain;

/// <summary>Compares company names without being distracted by capitals, punctuation or "Ltd".</summary>
public static partial class VendorName
{
    private static readonly HashSet<string> WordsToIgnore =
        ["ltd", "limited", "plc", "inc", "incorporated", "corp", "corporation", "llc", "co", "company", "the", "uk"];

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex Punctuation();

    /// <summary>"BRIGHTLINE COMPUTING LIMITED" and "Brightline Computing Ltd" both become "brightline computing".</summary>
    public static string Normalise(string name)
    {
        var plain = Punctuation().Replace(name.ToLowerInvariant().Replace("&", " and "), " ");
        var words = plain.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(word => !WordsToIgnore.Contains(word));
        return string.Join(' ', words);
    }

    /// <summary>How alike two names are, from 0 to 1, by counting the letter pairs they share.</summary>
    public static double Similarity(string first, string second)
    {
        var firstPairs = LetterPairs(first);
        var secondPairs = LetterPairs(second);
        if (firstPairs.Count == 0 || secondPairs.Count == 0) return 0;

        var unmatched = secondPairs.ToList();
        var shared = firstPairs.Count(pair => unmatched.Remove(pair));
        return 2.0 * shared / (firstPairs.Count + secondPairs.Count);
    }

    private static List<string> LetterPairs(string name)
    {
        var letters = Normalise(name).Replace(" ", "");
        return Enumerable.Range(0, Math.Max(0, letters.Length - 1)).Select(i => letters.Substring(i, 2)).ToList();
    }
}
