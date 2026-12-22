using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;
using Microsoft.Extensions.AI;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>Asks the AI model whether two similar company names are the same company.</summary>
public sealed class ModelVendorJudge(IChatClient client) : IVendorJudge
{
    private const string Instructions = """
        You compare a supplier name printed on an invoice with a name from the company's vendor master.
        Decide whether they are the same legal company. Differences in capitalisation, punctuation,
        "Ltd" versus "Limited", or "and" versus "&" do not matter.
        Similar-looking names of DIFFERENT companies are a known fraud pattern, so answer sameCompany = true
        only when you are clearly sure. When in doubt, answer false with a low confidence.
        Return JSON with sameCompany, confidence (0.0 to 1.0) and reason.
        """;

    private readonly StructuredAgent<VendorJudgement> _agent = new(client, "VendorJudge", Instructions);

    public async Task<VendorJudgement> JudgeAsync(string printedName, Vendor candidate, CancellationToken ct = default)
    {
        var question = $"Printed on invoice: \"{printedName}\"\nVendor master: \"{candidate.Name}\"";
        return await _agent.AskAsync(question, ct)
            ?? new VendorJudgement { SameCompany = false, Confidence = 0, Reason = StepTexts.UnreadableOpinion };
    }
}
