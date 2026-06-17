using System.Net.Http.Json;
using System.Text.Json;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities.Integration;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Integrations.Odbc;

public class OdbcHttpClient(IHttpClientFactory httpClientFactory, ILogger<OdbcHttpClient> logger)
{
    public async Task<OdbcTestResult> TestConnectionAsync(object connectionPayload, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("OdbcConnectorService");
        try
        {
            var response = await client.PostAsJsonAsync("/api/v1/odbc/test", connectionPayload, cancellationToken);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var msg = body.TryGetProperty("detail", out var d) ? d.GetString() : response.ReasonPhrase;
                return new OdbcTestResult(false, msg ?? "Connection failed", 0);
            }
            return new OdbcTestResult(
                body.GetProperty("success").GetBoolean(),
                body.GetProperty("message").GetString() ?? "",
                body.TryGetProperty("latency_ms", out var l) ? l.GetInt32() : 0);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "ODBC service unavailable");
            return new OdbcTestResult(false, $"ODBC service unavailable: {ex.Message}", 0);
        }
    }

    public async Task<IReadOnlyList<SchemaTableDto>> DiscoverTablesAsync(object connectionPayload, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("OdbcConnectorService");
        var response = await client.PostAsJsonAsync("/api/v1/odbc/discover", connectionPayload, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        var tables = body.GetProperty("tables");
        return tables.EnumerateArray().Select(t => new SchemaTableDto(
            t.GetProperty("schema").GetString() ?? "PUB",
            t.GetProperty("name").GetString() ?? "",
            t.GetProperty("type").GetString() ?? "TABLE",
            t.TryGetProperty("column_count", out var c) && c.ValueKind != JsonValueKind.Null ? c.GetInt32() : null
        )).ToList();
    }

    public async Task<IReadOnlyList<SchemaColumnDto>> GetColumnsAsync(object connectionPayload, string schema, string table, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("OdbcConnectorService");
        var url = $"/api/v1/odbc/columns?schema={Uri.EscapeDataString(schema)}&table={Uri.EscapeDataString(table)}";
        var response = await client.PostAsJsonAsync(url, connectionPayload, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        return body.GetProperty("columns").EnumerateArray().Select(c => new SchemaColumnDto(
            c.GetProperty("name").GetString() ?? "",
            c.GetProperty("data_type").GetString() ?? "",
            c.TryGetProperty("size", out var s) && s.ValueKind != JsonValueKind.Null ? s.GetInt32() : null,
            c.GetProperty("nullable").GetBoolean()
        )).ToList();
    }

    public async Task<TablePreviewDto> PreviewTableAsync(object connectionPayload, string schema, string table, int limit, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("OdbcConnectorService");
        var payload = new { connection = connectionPayload, schema, table, limit };
        var response = await client.PostAsJsonAsync("/api/v1/odbc/preview", payload, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        var columns = body.GetProperty("columns").EnumerateArray().Select(c => c.GetString() ?? "").ToList();
        var rows = body.GetProperty("rows").EnumerateArray()
            .Select(r => r.EnumerateObject().ToDictionary(p => p.Name, p => (object?)BoxJson(p.Value)))
            .ToList();
        return new TablePreviewDto(columns, rows);
    }

    public async Task<(IReadOnlyList<string> Columns, IReadOnlyList<Dictionary<string, object?>> Rows, int Count, string Mode)> ExtractTableAsync(
        object connectionPayload, TableMapping mapping, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("OdbcConnectorService");
        var fieldMappings = JsonSerializer.Deserialize<List<FieldMappingDto>>(mapping.FieldMappingsJson) ?? [];
        var columns = fieldMappings.Select(f => f.SourceField).Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        var payload = new
        {
            connection = connectionPayload,
            schema = mapping.SourceSchema,
            table = mapping.SourceTable,
            columns = columns.Count > 0 ? columns : null,
            incremental_column = mapping.IncrementalColumn,
            watermark = mapping.LastWatermark,
            limit = 5000
        };
        var response = await client.PostAsJsonAsync("/api/v1/odbc/extract", payload, cancellationToken);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        var resultColumns = body.GetProperty("columns").EnumerateArray().Select(c => c.GetString() ?? "").ToList();
        var rows = body.GetProperty("rows").EnumerateArray()
            .Select(r => r.EnumerateObject().ToDictionary(p => p.Name, p => (object?)BoxJson(p.Value)))
            .ToList();
        var count = body.GetProperty("count").GetInt32();
        var mode = body.TryGetProperty("mode", out var m) ? m.GetString() ?? "live" : "live";
        return (resultColumns, rows, count, mode);
    }

    private static object? BoxJson(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString(),
        JsonValueKind.Number => el.TryGetDecimal(out var d) ? d : el.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        _ => el.ToString()
    };
}
