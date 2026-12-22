using System.Net;
using System.Text.RegularExpressions;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Turns the Markdown from a converter into plain text. Tables become lined-up columns, so every number
/// stays in the right column. Marks such as # and ** are removed. No word or number is changed.
/// </summary>
public static partial class MarkdownToText
{
    /// <summary>Where the quantity, unit price and amount end on a line. A longer value moves its column to the right.</summary>
    private static readonly int[] ColumnEnds = [40, 53, 65];
    private const int Gap = 2;

    public static string Convert(string markdown)
    {
        var text = Comment().Replace(markdown.Replace("\r\n", "\n"), "");
        text = HtmlTable().Replace(text, table => HtmlRowsToMarkdown(table.Value));

        var output = new List<string>();
        var table = new List<string[]>();

        foreach (var line in text.Split('\n').Append(""))
        {
            if (line.TrimStart().StartsWith('|'))
            {
                if (!TableRuler().IsMatch(line)) table.Add(SplitCells(line));
                continue;
            }

            if (table.Count > 0)
            {
                output.Add("");
                output.AddRange(AlignTable(table));
                output.Add("");
                table.Clear();
            }

            var words = Clean(line);
            if (words.Length > 0) output.Add(words);
        }

        return string.Join('\n', output).Trim();
    }

    private static string[] SplitCells(string row) =>
        CellBorder().Split(row.Trim().Trim('|')).Select(Clean).ToArray();

    private static IEnumerable<string> AlignTable(List<string[]> rows)
    {
        // Two columns are usually a name and its value, such as "Invoice No | OF-8120".
        if (rows.All(row => row.Length == 2))
            return rows.Select(row => $"{row[0].TrimEnd(':')}: {row[1]}");

        // The first column starts on the left. Every other column ends at the same place on each line.
        var lines = rows.Select(row => row[0]).ToArray();
        for (var column = 1; column < rows.Max(row => row.Length); column++)
        {
            var cells = rows.Select(row => row.ElementAtOrDefault(column) ?? "").ToArray();
            var end = lines.Zip(cells, (line, cell) => line.Length + Gap + cell.Length).Append(ColumnEnds.ElementAtOrDefault(column - 1)).Max();
            lines = lines.Zip(cells, (line, cell) => line.PadRight(end - cell.Length) + cell).ToArray();
        }
        return lines;
    }

    /// <summary>Document Intelligence writes its tables as HTML inside the Markdown.</summary>
    private static string HtmlRowsToMarkdown(string table)
    {
        var rows = HtmlRow().Matches(table).Select(row =>
            "| " + string.Join(" | ", HtmlCell().Matches(row.Value).Select(cell => cell.Groups["text"].Value.ReplaceLineEndings(" ").Trim())) + " |");
        return "\n" + string.Join('\n', rows) + "\n";
    }

    private static string Clean(string text)
    {
        text = Heading().Replace(text.Trim(), "").Replace("**", "");
        text = EscapedMark().Replace(text, "$1");
        return WebUtility.HtmlDecode(text).Trim();
    }

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex("<table.*?</table>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex HtmlTable();

    [GeneratedRegex("<tr.*?</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex HtmlRow();

    [GeneratedRegex("<t[hd][^>]*>(?<text>.*?)</t[hd]>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex HtmlCell();

    /// <summary>The line of dashes under the table's heading.</summary>
    [GeneratedRegex(@"^[\s|:-]+$")]
    private static partial Regex TableRuler();

    [GeneratedRegex(@"(?<!\\)\|")]
    private static partial Regex CellBorder();

    [GeneratedRegex(@"^#{1,6}\s+")]
    private static partial Regex Heading();

    [GeneratedRegex(@"\\([\\`*_{}\[\]()#+\-.!|])")]
    private static partial Regex EscapedMark();
}
