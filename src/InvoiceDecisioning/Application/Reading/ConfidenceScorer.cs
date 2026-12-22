using System.Globalization;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

/// <summary>
/// Works out how far each field can be trusted. We don't ask the AI model how sure it is, because a
/// model can be confident and wrong. Each field starts at 1.0 and loses trust for each check it fails.
/// </summary>
public static class ConfidenceScorer
{
    private const double NotOnThePage = 0.5;
    private const double ReadingsDisagree = 0.5;
    private const double NotAValidDate = 0.5;
    private const double DoesNotAddUp = 0.4;
    private const decimal OnePenny = 0.01m;

    public static ReadingConfidence Score(InvoiceDetails first, InvoiceDetails? second, string page)
    {
        var card = new ScoreCard();

        ScoreText(card, "supplier", first.Supplier, second?.Supplier, page);
        ScoreText(card, "invoiceNumber", first.InvoiceNumber, second?.InvoiceNumber, page);
        ScoreText(card, "invoiceDate", first.InvoiceDate, second?.InvoiceDate, page);
        ScoreText(card, "currency", first.Currency, second?.Currency, page);

        ScoreAmount(card, "total", first.Total, second?.Total, page);
        if (first.Subtotal is not null) ScoreAmount(card, "subtotal", first.Subtotal, second?.Subtotal, page);
        if (first.Tax is not null) ScoreAmount(card, "tax", first.Tax, second?.Tax, page);

        CheckDate(card, first.InvoiceDate);
        CheckLinesAddUp(card, first);
        CheckTotalAddsUp(card, first);

        return card.ToConfidence();
    }

    private static void ScoreText(ScoreCard card, string field, string? value, string? secondValue, string page)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            card.Missing(field);
            return;
        }

        card.Start(field);
        if (!Simplify(page).Contains(Simplify(value)))
            card.Lower(field, NotOnThePage, FindingTexts.NotOnPage(field, value));
        if (!string.IsNullOrWhiteSpace(secondValue) && Simplify(secondValue) != Simplify(value))
            card.Lower(field, ReadingsDisagree, FindingTexts.ReadingsDisagree(field, value, secondValue));
    }

    private static void ScoreAmount(ScoreCard card, string field, decimal? value, decimal? secondValue, string page)
    {
        if (value is not { } amount)
        {
            card.Missing(field);
            return;
        }

        card.Start(field);
        if (!IsPrinted(amount, page))
            card.Lower(field, NotOnThePage, FindingTexts.NotOnPage(field, amount));
        if (secondValue is { } other && !Same(amount, other))
            card.Lower(field, ReadingsDisagree, FindingTexts.ReadingsDisagree(field, amount, other));
    }

    private static void CheckDate(ScoreCard card, string? date)
    {
        if (date is not null && !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            card.Lower("invoiceDate", NotAValidDate, FindingTexts.InvalidDate(date));
    }

    private static void CheckLinesAddUp(ScoreCard card, InvoiceDetails details)
    {
        if (details.LineItems.Count == 0 || details.Subtotal is not { } subtotal) return;

        var lines = details.LineItems.Sum(line => line.Amount);
        if (!Same(lines, subtotal))
            card.Lower("subtotal", DoesNotAddUp, FindingTexts.LinesDoNotAddUp(lines, subtotal));
    }

    private static void CheckTotalAddsUp(ScoreCard card, InvoiceDetails details)
    {
        if (details is not { Subtotal: { } subtotal, Tax: { } tax, Total: { } total } || Same(subtotal + tax, total)) return;

        card.Lower("total", DoesNotAddUp, FindingTexts.TotalDoesNotAddUp(subtotal, tax, total));
        card.Lower("subtotal", DoesNotAddUp);
    }

    private static bool Same(decimal first, decimal second) => Math.Abs(first - second) <= OnePenny;

    private static bool IsPrinted(decimal amount, string page) =>
        page.Contains(amount.ToString("N2", CultureInfo.InvariantCulture)) ||
        page.Contains(amount.ToString("0.00", CultureInfo.InvariantCulture));

    private static string Simplify(string text) =>
        new(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

    /// <summary>Keeps the running score of each field while the checks run.</summary>
    private sealed class ScoreCard
    {
        private readonly Dictionary<string, double> _scores = [];
        private readonly List<string> _notes = [];

        public void Start(string field) => _scores[field] = 1.0;

        public void Missing(string field)
        {
            _scores[field] = 0;
            _notes.Add(FindingTexts.FieldMissing(field));
        }

        public void Lower(string field, double factor, string? note = null)
        {
            if (_scores.TryGetValue(field, out var score)) _scores[field] = Math.Round(score * factor, 3);
            if (note is not null) _notes.Add(note);
        }

        public ReadingConfidence ToConfidence() => new(_scores, _notes);
    }
}
