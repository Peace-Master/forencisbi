using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ForensicPlatform.Infrastructure.Services;

public class DatabaseConnectivityMonitorHostedService(
    IServiceProvider serviceProvider,
    IOptions<HybridDatabaseSettings> hybridOptions,
    ILogger<DatabaseConnectivityMonitorHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(10, hybridOptions.Value.ConnectivityCheckSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var mode = scope.ServiceProvider.GetRequiredService<IDatabaseModeService>();
                var wasOnline = mode.IsOnline;
                await mode.CheckConnectivityAsync(stoppingToken);

                if (mode.IsOnline && !wasOnline)
                    logger.LogInformation("Supabase connection restored — cloud database active.");
                else if (!mode.IsOnline && wasOnline)
                    logger.LogWarning("Supabase connection lost — switched to offline SQLite.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Database connectivity monitor error");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}
