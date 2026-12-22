using System.ComponentModel;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Application;

// The application uses these interfaces instead of real tools. The classes behind them are in the
// Infrastructure folder, so nothing here depends on Ollama or files.

/// <summary>Copies a document into the fixed form.</summary>
public interface IInvoiceReader
{
    string Name { get; }
    Task<InvoiceDetails> ReadAsync(InvoiceDocument document, CancellationToken ct = default);
}

/// <summary>Gives an opinion on whether a printed name is the same company as a similar vendor.</summary>
public interface IVendorJudge
{
    Task<VendorJudgement> JudgeAsync(string printedName, Vendor candidate, CancellationToken ct = default);
}

/// <summary>The judge's opinion. The descriptions are sent to the AI model.</summary>
public sealed record VendorJudgement
{
    [Description("true only if both names clearly refer to the same legal company")]
    public required bool SameCompany { get; init; }

    [Description("How sure you are, from 0.0 to 1.0")]
    public required double Confidence { get; init; }

    [Description("One short sentence explaining the judgement")]
    public required string Reason { get; init; }
}
