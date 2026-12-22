using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;
using InvoiceDecisioning.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceDecisioning.Tests;

/// <summary>
/// The whole application, with two predictable stand-ins for the AI model, so the tests are fast and
/// never need Ollama. Passing the same storage to a second TestApp acts like restarting the program.
/// </summary>
internal sealed class TestApp
{
    private readonly IServiceProvider _services;

    private TestApp(IServiceProvider services) => _services = services;

    public static async Task<TestApp> StartAsync(IAuditStorage? storage = null)
    {
        var auditLog = await AuditLog.OpenAsync(storage ?? new InMemoryAuditStorage());
        return new TestApp(new ServiceCollection().AddInvoiceDecisioning(TestData.Files, StandInModels(), new FixedConverter(""), auditLog).BuildServiceProvider());
    }

    public static AiModels StandInModels() => new("stand-ins", new PerfectReader(), new FixedJudge(false, 0));

    public T Get<T>() where T : notnull => _services.GetRequiredService<T>();

    public Task<DecisionResult> DecideAsync(InvoiceDocument document) => Get<InvoiceDecider>().DecideAsync(document);
    public Task<DecisionResult> DecideAsync(string sample) => DecideAsync(TestData.Document(sample));
}

/// <summary>Stands in for the AI reader: returns exactly what is printed.</summary>
internal sealed class PerfectReader : IInvoiceReader
{
    public string Name => "stand-in reader (tests)";

    public Task<InvoiceDetails> ReadAsync(InvoiceDocument document, CancellationToken ct = default) =>
        Task.FromResult(LayoutParser.Parse(document.Text));
}

/// <summary>Stands in for Docling: always returns the same Markdown.</summary>
internal sealed class FixedConverter(string markdown) : IDocumentConverter
{
    public string Name => "stand-in converter (tests)";

    public Task<string> ToMarkdownAsync(string fileName, byte[] content, CancellationToken ct = default) => Task.FromResult(markdown);
}

/// <summary>Stands in for the AI judge: always gives the same answer.</summary>
internal sealed class FixedJudge(bool same, double confidence) : IVendorJudge
{
    public Task<VendorJudgement> JudgeAsync(string printedName, Vendor candidate, CancellationToken ct = default) =>
        Task.FromResult(new VendorJudgement { SameCompany = same, Confidence = confidence, Reason = "test" });
}
