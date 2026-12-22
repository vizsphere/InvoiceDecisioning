using InvoiceDecisioning.Application;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>The AI parts the application uses: one reads invoices, the other judges look-alike supplier names.</summary>
public sealed record AiModels(string Name, IInvoiceReader Reader, IVendorJudge Judge)
{
    /// <summary>Uses a model that runs on this machine, in Ollama.</summary>
    public static AiModels FromOllama(string endpoint, string model)
    {
        var client = new OllamaApiClient(new Uri(endpoint), model);
        var name = $"Ollama · {model}";
        return new AiModels(name, new ModelInvoiceReader(client, name), new ModelVendorJudge(client));
    }

    /// <summary>Loads the model early, so the first invoice doesn't also wait for it. The first real call reports any problem.</summary>
    public static async Task WarmUpAsync(string endpoint, string model)
    {
        try
        {
            IChatClient client = new OllamaApiClient(new Uri(endpoint), model);
            await client.GetResponseAsync("Reply with OK.", new ChatOptions { MaxOutputTokens = 1 });
        }
        catch (Exception)
        {
            // Not a decision, so nothing is lost here.
        }
    }
}
