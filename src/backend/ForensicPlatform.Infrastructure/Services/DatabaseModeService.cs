using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Infrastructure.Configuration;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Persistence.Sync;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ForensicPlatform.Infrastructure.Services;

public class DatabaseModeService(
    IConfiguration configuration,
    IOptions<HybridDatabaseSettings> hybridOptions,
    HybridDatabaseSyncService syncService,
    ILogger<DatabaseModeService> logger) : IDatabaseModeService
{
    private readonly object _lock = new();
    private bool _isOnline;
    private string? _lastError;

    public DatabaseStoreMode ActiveMode => IsOnline ? DatabaseStoreMode.Online : DatabaseStoreMode.Offline;
    public bool IsOnline
    {
        get { lock (_lock) return _isOnline; }
        private set { lock (_lock) _isOnline = value; }
    }

    public bool IsRemoteConfigured => DatabaseConnectionFactory.IsRemoteConfigured(configuration);
    public DateTime? LastCheckedAt { get; private set; }
    public DateTime? LastSyncedAt { get; private set; }

    public string? LastError
    {
        get { lock (_lock) return _lastError; }
        private set { lock (_lock) _lastError = value; }
    }

    public async Task<bool> CheckConnectivityAsync(CancellationToken cancellationToken = default)
    {
        LastCheckedAt = DateTime.UtcNow;

        if (!IsRemoteConfigured)
        {
            IsOnline = false;
            LastError = "Supabase is not configured (set Supabase:PoolerRegion from your dashboard).";
            return false;
        }

        var connectionString = DatabaseConnectionFactory.TryResolveRemoteConnectionString(configuration);
        if (connectionString is null)
        {
            IsOnline = false;
            LastError = "Remote connection string could not be resolved.";
            return false;
        }

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            var wasOffline = !IsOnline;
            IsOnline = true;
            LastError = null;

            if (wasOffline && hybridOptions.Value.SyncOnReconnect)
                await SyncLocalToRemoteAsync(cancellationToken);

            return true;
        }
        catch (Exception ex)
        {
            IsOnline = false;
            LastError = ex.Message;
            logger.LogDebug(ex, "Supabase connectivity check failed; using local SQLite.");
            return false;
        }
    }

    public async Task<bool> SyncLocalToRemoteAsync(CancellationToken cancellationToken = default)
    {
        if (!IsRemoteConfigured)
            return false;

        try
        {
            await syncService.SyncLocalToRemoteAsync(cancellationToken);
            LastSyncedAt = DateTime.UtcNow;
            LastError = null;
            return true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            logger.LogError(ex, "Hybrid database sync failed.");
            return false;
        }
    }
}
