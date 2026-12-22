using System.Text.Json;
using System.Text.Json.Serialization;
using InvoiceDecisioning.Application;
using InvoiceDecisioning.Domain;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>Loads the JSON files in the data folder.</summary>
public sealed class DataFiles(string dataFolder)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public string DocumentsFolder => Path.Combine(dataFolder, "documents");

    public ApprovalPolicy LoadPolicy()
    {
        var policy = Load<ApprovalPolicy>("policy", "approval-policy.json");
        if (policy.ApprovalMatrix.All(band => band.UpTo is not null))
            throw new InvalidDataException("The approval matrix needs a final band with no upper limit.");
        return policy;
    }

    public IReadOnlyDictionary<string, string> LoadFindingTexts() => Load<Dictionary<string, string>>("texts", "finding-texts.json");
    public CompanyRecordsFile LoadCompanyRecords() => Load<CompanyRecordsFile>("reference", "reference-data.json");
    public ReferenceSet LoadReferenceSet() => Load<ReferenceSet>("eval", "reference-set.json");
    public ReleaseGates LoadReleaseGates() => Load<ReleaseGates>("eval", "gates.json");

    public static IReadOnlyList<HumanVerdict> LoadVerdicts(string path) => File.ReadLines(path)
        .Where(line => !string.IsNullOrWhiteSpace(line))
        .Select(line => JsonSerializer.Deserialize<HumanVerdict>(line, Json)!)
        .ToList();

    private T Load<T>(string folder, string file)
    {
        var path = Path.Combine(dataFolder, folder, file);
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) ?? throw new InvalidDataException($"{path} is empty.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path} is not valid: {ex.Message}", ex);
        }
    }
}
