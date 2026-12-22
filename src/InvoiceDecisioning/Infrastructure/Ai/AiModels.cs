using System.ClientModel.Primitives;
using Azure.Identity;
using InvoiceDecisioning.Application;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;
using OpenAI.Chat;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>The AI parts the application uses: one reads invoices, the other judges look-alike supplier names.</summary>
public sealed record AiModels(string Name, IInvoiceReader Reader, IVendorJudge Judge)
{
    /// <summary>Uses a model that runs on this machine, in Ollama.</summary>
    public static AiModels FromOllama(string endpoint, string model)
    {
        var client = new OllamaApiClient(new Uri(endpoint), model);
        var name = $"Ollama · {model}";
        return Create(name, client);
    }

    /// <summary>
    /// Uses a model deployed in Azure AI Foundry. It signs in with Entra ID: your own "az login" on
    /// your machine, or the managed identity in Azure. There are no API keys.
    /// </summary>
    public static AiModels FromFoundry(string? endpoint, string deployment)
    {
        if (string.IsNullOrWhiteSpace(endpoint))
            throw new InvalidOperationException("Set FOUNDRY_ENDPOINT, for example https://<resource>.openai.azure.com/openai/v1/");

        var signIn = new BearerTokenPolicy(new DefaultAzureCredential(), "https://cognitiveservices.azure.com/.default");
        var client = new ChatClient(deployment, signIn, new OpenAIClientOptions { Endpoint = new Uri(endpoint) }).AsIChatClient();
        return Create($"Azure AI Foundry · {deployment}", client);
    }

    private static AiModels Create(string name, IChatClient client) =>
        new(name, new ModelInvoiceReader(client, name), new ModelVendorJudge(client));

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
