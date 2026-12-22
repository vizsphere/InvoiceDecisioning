namespace InvoiceDecisioning.Domain;

/// <summary>How far each field can be trusted, from 0 to 1, with notes explaining any doubt.</summary>
public sealed class ReadingConfidence(IReadOnlyDictionary<string, double> scores, IReadOnlyList<string> notes)
{
    public static readonly ReadingConfidence None = new(new Dictionary<string, double>(), []);

    public IReadOnlyDictionary<string, double> Scores { get; } = scores;
    public IReadOnlyList<string> Notes { get; } = notes;

    /// <summary>The weakest field decides: one doubtful number is enough to stop an automatic approval.</summary>
    public double Overall => Scores.Count == 0 ? 0 : Scores.Values.Min();

    public IEnumerable<string> FieldsBelow(double floor) =>
        Scores.Where(score => score.Value < floor).Select(score => score.Key);
}
