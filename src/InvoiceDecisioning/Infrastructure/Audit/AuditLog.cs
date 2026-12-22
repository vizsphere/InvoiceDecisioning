using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InvoiceDecisioning.Application;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>
/// The audit log as a chain. Each record carries the fingerprint of the record before it, like
/// numbered pages in a bound book. If an old record is changed, its fingerprint no longer matches.
/// </summary>
public sealed class AuditLog : IAuditLog
{
    private const string StartOfChain = "genesis";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IAuditStorage _storage;
    private readonly List<AuditRecord> _records;
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    private AuditLog(IAuditStorage storage, List<AuditRecord> records)
    {
        _storage = storage;
        _records = records;
    }

    public string Location => _storage.Location;
    public IReadOnlyList<AuditRecord> Records => _records;

    /// <summary>Opens the log and reads the existing records, so the chain continues after a restart.</summary>
    public static async Task<AuditLog> OpenAsync(IAuditStorage storage, CancellationToken ct = default)
    {
        var lines = await storage.ReadLinesAsync(ct);
        var records = lines.Where(line => line.Length > 0).Select(line => JsonSerializer.Deserialize<AuditRecord>(line, Json)!);
        return new AuditLog(storage, records.ToList());
    }

    public static AuditLog InMemory() => new(new InMemoryAuditStorage(), []);

    public async Task<AuditRecord> AppendAsync(AuditRecord record, CancellationToken ct = default)
    {
        await _oneAtATime.WaitAsync(ct);
        try
        {
            var linked = record with { Seq = _records.Count, PrevHash = _records.LastOrDefault()?.Hash ?? StartOfChain };
            var complete = linked with { Hash = Fingerprint(linked) };

            await _storage.AppendLineAsync(JsonSerializer.Serialize(complete, Json), ct);
            _records.Add(complete);
            return complete;
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    public long? FindFirstBrokenRecord() => FindFirstBrokenRecord(_records);

    public static long? FindFirstBrokenRecord(IEnumerable<AuditRecord> records)
    {
        var previousHash = StartOfChain;
        foreach (var record in records)
        {
            if (record.PrevHash != previousHash || record.Hash != Fingerprint(record)) return record.Seq;
            previousHash = record.Hash;
        }
        return null;
    }

    /// <summary>The fingerprint covers the whole record except the fingerprint itself.</summary>
    private static string Fingerprint(AuditRecord record)
    {
        var text = JsonSerializer.Serialize(record with { Hash = "" }, Json);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
