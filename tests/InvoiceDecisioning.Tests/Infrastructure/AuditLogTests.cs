using InvoiceDecisioning.Application;
using InvoiceDecisioning.Infrastructure;

namespace InvoiceDecisioning.Tests;

public class AuditLogTests
{
    private static AuditRecord Record(string id, decimal total) => new()
    {
        DocumentId = id, Total = total, Decision = "Approve", DecidedBy = "agent",
        Findings = [], Reader = "test", PolicyVersion = "test",
    };

    [Fact]
    public async Task Every_record_is_linked_to_the_one_before()
    {
        var log = AuditLog.InMemory();
        var first = await log.AppendAsync(Record("A", 100));
        var second = await log.AppendAsync(Record("B", 200));

        Assert.Equal(first.Hash, second.PrevHash);
        Assert.Null(log.FindFirstBrokenRecord());
    }

    [Fact]
    public async Task Changing_an_old_record_is_detected()
    {
        var log = AuditLog.InMemory();
        await log.AppendAsync(Record("A", 12000));
        await log.AppendAsync(Record("B", 140000));
        await log.AppendAsync(Record("C", 1850));

        var changed = log.Records.ToList();
        changed[1] = changed[1] with { Total = 40000 };   // £140,000 quietly becomes £40,000

        Assert.Equal(1, AuditLog.FindFirstBrokenRecord(changed));
    }

    [Fact]
    public async Task A_record_without_an_invoice_date_is_stored_as_before()
    {
        // Logs written before the date was added must keep the same text, and so the same fingerprint.
        var storage = new InMemoryAuditStorage();
        await (await AuditLog.OpenAsync(storage)).AppendAsync(Record("A", 100));

        Assert.DoesNotContain("invoiceDate", (await storage.ReadLinesAsync()).Single());
    }

    [Fact]
    public async Task A_log_written_by_the_first_version_still_verifies()
    {
        // Real lines from the version before the code was restructured.
        var storage = new FileAuditStorage(Path.Combine(AppContext.BaseDirectory, "Infrastructure", "audit-v1.jsonl"));
        var log = await AuditLog.OpenAsync(storage);

        Assert.Equal(4, log.Records.Count);
        Assert.Null(log.FindFirstBrokenRecord());
    }

    [Fact]
    public async Task The_file_log_continues_after_a_restart()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audit-{Guid.NewGuid():N}.jsonl");
        try
        {
            await (await AuditLog.OpenAsync(new FileAuditStorage(path))).AppendAsync(Record("A", 100));

            var reopened = await AuditLog.OpenAsync(new FileAuditStorage(path));
            var second = await reopened.AppendAsync(Record("B", 200));

            Assert.Equal(1, second.Seq);
            Assert.Null(reopened.FindFirstBrokenRecord());
        }
        finally
        {
            File.Delete(path);
        }
    }
}
