using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using InvoiceDecisioning.Application;

namespace InvoiceDecisioning.Infrastructure;

/// <summary>
/// Converts documents with Docling, a free tool that runs on your own machine, so the documents never
/// leave it. Start it with "docker compose up -d". See docs/09-converting-documents.md.
/// </summary>
public sealed class DoclingConverter(string endpoint) : IDocumentConverter
{
    private readonly HttpClient _http = new() { BaseAddress = new Uri(endpoint), Timeout = TimeSpan.FromMinutes(5) };

    public string Name => "Docling";

    public async Task<string> ToMarkdownAsync(string fileName, byte[] content, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(content), "files", fileName },
            { new StringContent("md"), "to_formats" },
            { new StringContent("placeholder"), "image_export_mode" },
        };

        try
        {
            using var response = await _http.PostAsync("/v1/convert/file", form, ct);
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnsupportedMediaType or HttpStatusCode.UnprocessableEntity)
                return "";   // Docling is fine, but it can't read this file

            response.EnsureSuccessStatusCode();
            var reply = await response.Content.ReadFromJsonAsync<Reply>(ct);
            return reply is { Status: "success" or "partial_success" } ? reply.Document?.Markdown ?? "" : "";
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            throw new ConverterUnavailableException($"Docling at {endpoint} did not convert {fileName}: {ex.Message} Start it with: docker compose up -d", ex);
        }
    }

    private sealed record Reply([property: JsonPropertyName("document")] Converted? Document, [property: JsonPropertyName("status")] string? Status);

    private sealed record Converted([property: JsonPropertyName("md_content")] string? Markdown);
}
