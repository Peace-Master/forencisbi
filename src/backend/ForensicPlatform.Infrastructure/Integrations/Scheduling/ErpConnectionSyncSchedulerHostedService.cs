using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Integrations.Scheduling;

/// <summary>
/// Polls all active ERP/database connections and runs scheduled imports.
/// Real-time schedules (1–5 min) apply only to live integrations (ERP API, ODBC, direct DB).
/// </summary>
public class ErpConnectionSyncSchedulerHostedService(IServiceProvider serviceProvider, ILogger<ErpConnectionSyncSchedulerHostedService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var importService = scope.ServiceProvider.GetRequiredService<IErpImportService>();

                var connections = await db.ErpConnections
                    .Where(c => c.IsActive && !c.IsDeleted && c.Schedule != Domain.Enums.ImportSchedule.Manual)
                    .ToListAsync(stoppingToken);

                var now = DateTime.UtcNow;
                foreach (var connection in connections.Where(c => DataSources.LiveConnectionHelper.IsSyncDue(c, now)))
                {
                    logger.LogInformation(
                        "Running scheduled import for {Connection} ({Method}, {Schedule})",
                        connection.Name, connection.IntegrationMethod, connection.Schedule);

                    await importService.RunImportAsync(connection.Id, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "ERP connection sync scheduler error");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
