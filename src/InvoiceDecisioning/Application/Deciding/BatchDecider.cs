namespace InvoiceDecisioning.Application;

/// <summary>Decides many invoices, one after the other.</summary>
public sealed class BatchDecider(InvoiceDecider decider, IDocumentStore documents)
{
    public async Task<IReadOnlyList<DecisionResult>> DecideAllAsync(IEnumerable<string> paths, CancellationToken ct = default)
    {
        var results = new List<DecisionResult>();
        foreach (var path in paths)
        {
            var document = await documents.LoadAsync(path, ct);
            results.Add(await decider.DecideAsync(document, ct));
        }
        return results;
    }
}
