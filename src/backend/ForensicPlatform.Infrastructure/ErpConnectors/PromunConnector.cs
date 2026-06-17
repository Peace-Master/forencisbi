using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Services;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.ErpConnectors;

public class PromunConnector(IPromunIntegrationService promunService, ILogger<PromunConnector> logger) : IErpConnector
{
    public async Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Running Promun ODBC sync for connection {ConnectionId}", connection.Id);
        var job = await promunService.RunSyncAsync(connection.Id, ImportSchedule.Manual, cancellationToken);
        return new ImportResult(job.RecordsImported, job.RecordsFailed);
    }
}
