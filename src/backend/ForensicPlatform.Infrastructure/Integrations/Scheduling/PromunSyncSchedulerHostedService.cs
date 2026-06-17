using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Integrations.Scheduling;

public class PromunSyncSchedulerHostedService(IServiceProvider serviceProvider, ILogger<PromunSyncSchedulerHostedService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<Persistence.ApplicationDbContext>();
                var promun = scope.ServiceProvider.GetRequiredService<IPromunIntegrationService>();

                var due = db.Set<Domain.Entities.Integration.SyncScheduleConfig>()
                    .Where(s => s.IsEnabled && !s.IsDeleted && s.NextRunAt != null && s.NextRunAt <= DateTime.UtcNow)
                    .ToList();

                foreach (var schedule in due)
                {
                    logger.LogInformation("Running scheduled Promun sync for connection {ConnectionId}", schedule.ErpConnectionId);
                    await promun.RunSyncAsync(schedule.ErpConnectionId, schedule.Schedule, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Promun sync scheduler error");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
