using System.Net.Http.Json;
using System.Text.Json;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Infrastructure.ErpConnectors;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Services;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.DataSources;

public class RestApiImportConnector(
    IHttpClientFactory httpClientFactory,
    ApplicationDbContext db,
    ILogger<RestApiImportConnector> logger) : IErpConnector
{
    public async Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default)
    {
        var config = JsonSerializer.Deserialize<RestApiConnectionConfig>(connection.ConnectionConfigJson)
            ?? throw new InvalidOperationException("Invalid REST API configuration.");

        var client = httpClientFactory.CreateClient("ErpRestApi");
        client.BaseAddress = new Uri(config.ApiBaseUrl.TrimEnd('/') + "/");
        if (!string.IsNullOrWhiteSpace(config.ApiKey))
            client.DefaultRequestHeaders.Add("X-Api-Key", config.ApiKey);

        try
        {
            var payments = await client.GetFromJsonAsync<List<PaymentImportDto>>("payments", cancellationToken) ?? [];
            foreach (var p in payments)
            {
                db.Payments.Add(new Payment
                {
                    TenantId = connection.TenantId,
                    PaymentNumber = p.PaymentNumber,
                    InvoiceNumber = p.InvoiceNumber,
                    Amount = p.Amount,
                    PaymentDate = p.PaymentDate,
                    VendorName = p.VendorName,
                    SourceSystem = connection.ConnectorType.ToString()
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            return new ImportResult(payments.Count, 0);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "REST API import failed for {ConnectionId} — ensure ERP exposes GET /payments", connection.Id);
            return new ImportResult(0, 1);
        }
    }

    private sealed record PaymentImportDto(string PaymentNumber, string? InvoiceNumber, decimal Amount, DateTime PaymentDate, string? VendorName);
}
