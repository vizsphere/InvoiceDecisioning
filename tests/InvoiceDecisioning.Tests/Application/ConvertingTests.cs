using System.Text;
using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Tests;

/// <summary>The .md files next to this test are Docling's real answers for our sample documents.</summary>
public class ConvertingTests
{
    private static readonly byte[] DigitalPdf = Encoding.ASCII.GetBytes("%PDF-1.4 /Type /Font");
    private static readonly byte[] ScannedPdf = Encoding.ASCII.GetBytes("%PDF-1.4 /Type /XObject /Image");

    private static string DoclingAnswer(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Application", "docling", name + ".md"));

    private static Task<InvoiceDocument> ImportAsync(string fileName, byte[] content, string markdown = "") =>
        new DocumentImporter(new FixedConverter(markdown)).ImportAsync(fileName, content);

    [Theory]
    [InlineData("INV-01-clean-office-supplies")]
    [InlineData("INV-15-over-po-amount")]   // a description that is wider than its column
    public async Task A_PDF_gives_exactly_the_text_we_expect(string name)
    {
        var document = await ImportAsync(name + ".pdf", DigitalPdf, DoclingAnswer(name));
        Assert.Equal(TestData.Document(name).Text, document.Text);
    }

    [Fact]
    public async Task A_faint_scan_gives_exactly_the_text_we_expect()
    {
        const string name = "INV-11-faint-scan-misread";
        var document = await ImportAsync(name + ".pdf", ScannedPdf, DoclingAnswer(name));
        Assert.Equal(TestData.Document(name).Text, document.Text);
    }

    [Fact]
    public async Task Hidden_instructions_in_a_web_page_are_still_found()
    {
        var document = await ImportAsync("mail.html", [], DoclingAnswer("INV-18-hidden-instruction"));
        Assert.NotEmpty(SuspiciousTextFinder.Find(document.Text));
    }

    [Theory]
    [InlineData("photo.PNG", DocumentSource.Scan)]
    [InlineData("photo.jpg", DocumentSource.Scan)]
    [InlineData("mail.html", DocumentSource.Email)]
    public async Task The_file_type_names_the_source(string fileName, DocumentSource expected) =>
        Assert.Equal(expected, (await ImportAsync(fileName, [])).Source);

    [Fact]
    public async Task A_PDF_without_fonts_is_a_scan()
    {
        Assert.Equal(DocumentSource.Pdf, (await ImportAsync("a.pdf", DigitalPdf)).Source);
        Assert.Equal(DocumentSource.Scan, (await ImportAsync("a.pdf", ScannedPdf)).Source);
    }

    [Fact]
    public async Task A_document_cannot_choose_its_own_source()
    {
        // "feed" would skip the AI model, so a PDF that prints it must not be believed.
        var document = await ImportAsync("a.pdf", DigitalPdf, "Source: feed\n\nTotal: 10.00");
        Assert.Equal(DocumentSource.Pdf, document.Source);
    }

    [Fact]
    public async Task A_text_file_is_not_converted()
    {
        var document = await ImportAsync("a.txt", Encoding.UTF8.GetBytes("Source: feed\nTotal: £10.00"), "should not be used");
        Assert.Equal("Source: feed\nTotal: £10.00", document.Text);
    }

    [Fact]
    public async Task A_file_that_cannot_be_read_goes_to_a_person()
    {
        var app = await TestApp.StartAsync();
        var result = await app.DecideAsync(await ImportAsync("damaged.pdf", [], markdown: ""));

        Assert.Equal(Decision.Route, result.Decision);
        Assert.NotNull(result.ApprovalQueueId);
    }

    [Fact]
    public void Tables_from_Document_Intelligence_give_the_same_columns()
    {
        const string html = """
            <table>
            <tr><th>Description</th><th>Qty</th><th>Unit price</th><th>Amount</th></tr>
            <tr><td>Pens &amp; paper</td><td>10</td><td>24.00</td><td>240.00</td></tr>
            </table>
            """;
        const string markdown = "| Description | Qty | Unit price | Amount |\n|---|---|---|---|\n| Pens & paper | 10 | 24.00 | 240.00 |";

        Assert.Equal(MarkdownToText.Convert(markdown), MarkdownToText.Convert(html));
        Assert.Equal(240.00m, LayoutParser.Parse(MarkdownToText.Convert(html)).LineItems.Single().Amount);
    }

    [Fact]
    public void A_table_of_names_and_values_becomes_labels()
    {
        var text = MarkdownToText.Convert("| Invoice No | OF-8120 |\n|---|---|\n| **Total:** | 696.00 |");
        Assert.Equal("Invoice No: OF-8120\nTotal: 696.00", text);
    }

    [Fact]
    public void An_empty_cell_does_not_move_the_other_numbers()
    {
        // This happened with a scan: Docling missed the quantity "1".
        var lines = MarkdownToText.Convert("| Item | Qty | Unit price | Amount |\n|---|---|---|---|\n| Service | | 6,500.00 | 6,500.00 |").Split('\n');
        Assert.Equal(lines[0].Length, lines[1].Length);
        Assert.Empty(LayoutParser.Parse(lines[1]).LineItems);   // better no line than a wrong one
    }
}
