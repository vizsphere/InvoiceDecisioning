namespace InvoiceDecisioning.Infrastructure;

/// <summary>The settings. Each one can be changed with an environment variable.</summary>
public sealed record AppSettings
{
    public string OllamaEndpoint { get; init; } = Read("OLLAMA_ENDPOINT") ?? "http://localhost:11434";
    public string OllamaModel { get; init; } = Read("OLLAMA_MODEL") ?? "llama3.1:8b";
    public bool UseFoundry { get; init; }
    public string? FoundryEndpoint { get; init; } = Read("FOUNDRY_ENDPOINT");
    public string FoundryDeployment { get; init; } = Read("FOUNDRY_DEPLOYMENT") ?? "gpt-4.1-mini";
    public string DoclingEndpoint { get; init; } = Read("DOCLING_ENDPOINT") ?? "http://localhost:5001";
    public string AuditFile { get; init; } = Read("AUDIT_FILE") ?? Path.Combine("out", "audit.jsonl");
    public string LogFile { get; init; } = Path.Combine("out", "logs", "decisions.jsonl");
    public string DataFolder { get; init; } = Read("DATA_FOLDER") ?? Path.Combine(AppContext.BaseDirectory, "data");

    private static string? Read(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : null;
}
