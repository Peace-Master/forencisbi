using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Infrastructure.Configuration;
using ForensicPlatform.Application.Features.Auth.Commands;
using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.DataSources;
using ForensicPlatform.Infrastructure.ErpConnectors;
using ForensicPlatform.Infrastructure.Identity;
using ForensicPlatform.Infrastructure.Integrations.Odbc;
using ForensicPlatform.Infrastructure.Integrations.Promun;
using ForensicPlatform.Infrastructure.Integrations.Scheduling;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Persistence.Sync;
using ForensicPlatform.Infrastructure.Persistence.Repositories;
using ForensicPlatform.Infrastructure.Persistence.Seed;
using ForensicPlatform.Infrastructure.Security;
using ForensicPlatform.Infrastructure.Services;
using ForensicPlatform.Infrastructure.Services.Analytics;
using ForensicPlatform.Infrastructure.Services.Email;
using ForensicPlatform.Infrastructure.Services.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace ForensicPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<HybridDatabaseSettings>(configuration.GetSection(HybridDatabaseSettings.SectionName));
        services.AddSingleton<HybridDatabaseSyncService>();
        services.AddSingleton<IDatabaseModeService, DatabaseModeService>();

        var isHybrid = DatabaseConnectionFactory.IsHybridProvider(configuration);
        var provider = configuration["DatabaseProvider"] ?? "Postgres";

        services.AddScoped<ApplicationDbContext>(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

            if (isHybrid)
            {
                var mode = sp.GetRequiredService<IDatabaseModeService>();
                if (mode.IsOnline && DatabaseConnectionFactory.IsRemoteConfigured(config))
                    optionsBuilder.UseNpgsql(DatabaseConnectionFactory.TryResolveRemoteConnectionString(config)!);
                else
                    optionsBuilder.UseSqlite(DatabaseConnectionFactory.ResolveLocalConnectionString(config));
            }
            else if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                optionsBuilder.UseSqlite(DatabaseConnectionFactory.ResolveConnectionString(config));
            }
            else
            {
                optionsBuilder.UseNpgsql(DatabaseConnectionFactory.ResolveConnectionString(config));
            }

            return new ApplicationDbContext(optionsBuilder.Options);
        });

        if (isHybrid && configuration.GetSection(HybridDatabaseSettings.SectionName).Get<HybridDatabaseSettings>()?.Enabled != false)
            services.AddHostedService<DatabaseConnectivityMonitorHostedService>();

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IAnalyticsService, AnalyticsHttpService>();
        services.AddScoped<IAutoAnalyticsService, AutoAnalyticsService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.Configure<AnalyticsReportSettings>(configuration.GetSection(AnalyticsReportSettings.SectionName));
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IAnalyticsReportService, AnalyticsReportService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IErpImportService, ErpImportService>();
        services.AddScoped<IReportService, JasperReportService>();
        services.AddScoped<IReportShareService, ReportShareService>();
        services.AddScoped<IThesisDataImporter, ThesisDataImporter>();
        services.AddScoped<IDemoDataSeeder, DemoDataSeeder>();
        services.AddScoped<ISystemDataResetService, SystemDataResetService>();
        services.AddScoped<ILiveNotificationDispatcher, LiveNotificationDispatcher>();
        services.AddScoped<ITransactionFlagService, TransactionFlagService>();
        services.AddScoped<IPosFraudDetectionService, Services.Pos.PosFraudDetectionService>();
        services.AddMemoryCache();
        services.AddScoped<ICredentialVaultService, CredentialVaultService>();
        services.AddScoped<OdbcHttpClient>();
        services.AddScoped<PromunEtlPipeline>();
        services.AddScoped<IPromunIntegrationService, PromunIntegrationService>();
        services.AddHostedService<PromunSyncSchedulerHostedService>();
        services.AddHostedService<ErpConnectionSyncSchedulerHostedService>();

        var redisConfig = ConfigurationOptions.Parse(configuration.GetConnectionString("Redis") ?? "localhost:6379");
        redisConfig.AbortOnConnectFail = false;
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfig));

        services.AddHttpClient("AnalyticsService", client =>
        {
            client.BaseAddress = new Uri(configuration["AnalyticsService:BaseUrl"] ?? "http://localhost:8000");
        });

        services.AddHttpClient("JasperReportService", client =>
        {
            client.BaseAddress = new Uri(configuration["JasperReportService:BaseUrl"] ?? "http://localhost:9002");
            client.Timeout = TimeSpan.FromMinutes(2);
        });

        services.AddHttpClient("OdbcConnectorService", client =>
        {
            client.BaseAddress = new Uri(configuration["OdbcConnectorService:BaseUrl"] ?? "http://localhost:9003");
            client.Timeout = TimeSpan.FromMinutes(5);
        });

        services.AddHttpClient("ErpRestApi");

        services.AddScoped<DirectDatabaseImportConnector>();
        services.AddScoped<FolderImportConnector>();
        services.AddScoped<RestApiImportConnector>();
        services.AddScoped<SageEvolutionConnector>();
        services.AddScoped<SapConnector>();
        services.AddScoped<GenericFileConnector>();
        services.AddScoped<PromunConnector>();

        return services;
    }
}
