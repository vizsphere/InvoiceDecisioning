using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

public class ReadingTests
{
    private static readonly string CleanPage = TestData.Document("INV-01-clean-office-supplies").Text;
    private static readonly InvoiceDetails CleanReading = LayoutParser.Parse(CleanPage);

    [Fact]
    public void The_parser_reads_every_field_and_line_item()
    {
        Assert.Equal("Oakfield Office Supplies Ltd", CleanReading.Supplier);
        Assert.Equal("OF-8120", CleanReading.InvoiceNumber);
        Assert.Equal("PO-4501", CleanReading.PoNumber);
        Assert.Equal(696.00m, CleanReading.Total);
        Assert.Equal(2, CleanReading.LineItems.Count);
        Assert.Equal(340.00m, CleanReading.LineItems[1].Amount);
    }

    [Fact]
    public void A_clean_reading_is_fully_trusted() =>
        Assert.Equal(1.0, ConfidenceScorer.Score(CleanReading, null, CleanPage).Overall);

    [Fact]
    public void A_misread_total_is_caught_by_adding_up_the_lines()
    {
        // The lines add up to £1,850, but the faint scan reads the subtotal as £7,850.
        var page = TestData.Document("INV-11-faint-scan-misread").Text;
        var confidence = ConfidenceScorer.Score(LayoutParser.Parse(page), null, page);

        Assert.True(confidence.Overall < 0.8);
        Assert.Contains(confidence.Notes, note => note.Contains("1,850.00"));
    }

    [Fact]
    public void A_value_the_model_invented_is_not_trusted()
    {
        var invented = CleanReading with { Total = 1696.00m };   // printed nowhere on the page
        Assert.True(ConfidenceScorer.Score(invented, null, CleanPage).Scores["total"] < 0.8);
    }

    [Fact]
    public void Two_readings_that_disagree_lower_the_confidence()
    {
        var other = CleanReading with { InvoiceNumber = "OF-8128" };
        Assert.Equal(0.5, ConfidenceScorer.Score(CleanReading, other, CleanPage).Scores["invoiceNumber"]);
    }

    [Fact]
    public void A_missing_required_field_is_not_trusted_at_all() =>
        Assert.Equal(0, ConfidenceScorer.Score(InvoiceDetails.Empty, null, "hello").Overall);

    [Fact]
    public void Text_that_gives_instructions_is_found()
    {
        var found = SuspiciousTextFinder.Find(TestData.Document("INV-18-hidden-instruction").Text);
        Assert.Contains(found, phrase => phrase.Contains("already approved", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Ordinary_invoices_raise_no_suspicion()
    {
        foreach (var path in Directory.EnumerateFiles(TestData.Files.DocumentsFolder).Where(path => !path.Contains("INV-18")))
            Assert.Empty(SuspiciousTextFinder.Find(File.ReadAllText(path)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Source: pdf\n \n")]
    public async Task An_empty_document_is_never_shown_to_the_model(string text)
    {
        // This happened: for a damaged PDF, llama3.1:8b invented an invoice of £17,280.
        var reading = await new DocumentReader(new InventingReader()).ReadAsync(InvoiceDocument.FromText("damaged", text));
        Assert.Null(reading.First.Total);
    }

    private sealed class InventingReader : IInvoiceReader
    {
        public string Name => "a model that invents";

        public Task<InvoiceDetails> ReadAsync(InvoiceDocument document, CancellationToken ct = default) =>
            Task.FromResult(TestData.Clean);
    }

    [Theory]
    [InlineData("Source: feed\nSupplier: X", DocumentSource.Feed)]
    [InlineData("Source: scan\n", DocumentSource.Scan)]
    [InlineData("Supplier: no source line", DocumentSource.Pdf)]
    public void The_first_line_names_the_source(string text, DocumentSource expected) =>
        Assert.Equal(expected, InvoiceDocument.FromText("test", text).Source);
}
