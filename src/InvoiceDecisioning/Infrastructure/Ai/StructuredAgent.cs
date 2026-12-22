using System.Text.Json;
using InvoiceDecisioning.Application;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>An AI agent that must answer with a filled-in <typeparamref name="TAnswer"/>, never with free text.</summary>
public sealed class StructuredAgent<TAnswer>(IChatClient client, string agentName, string instructions) where TAnswer : class
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly AIAgent _agent = new ChatClientAgent(client, new ChatClientAgentOptions
    {
        Name = agentName,
        ChatOptions = new ChatOptions { Instructions = instructions, Temperature = 0 },
    });

    /// <summary>
    /// Returns null when the reply can't be used. Callers then choose the safe option: a person.
    /// If Ollama isn't running, the error is passed on, because that is not the invoice's fault.
    /// </summary>
    public async Task<TAnswer?> AskAsync(string question, CancellationToken ct)
    {
        try
        {
            var reply = await _agent.RunAsync<TAnswer>(question, serializerOptions: Json, cancellationToken: ct);
            return reply.Result;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            Telemetry.ModelFailures.Add(1, new KeyValuePair<string, object?>("agent", agentName));
            return null;
        }
    }
}
