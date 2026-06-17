namespace ForensicPlatform.Application.Common.Interfaces;

public enum DatabaseStoreMode
{
    Offline,
    Online
}

public interface IDatabaseModeService
{
    DatabaseStoreMode ActiveMode { get; }
    bool IsOnline { get; }
    bool IsRemoteConfigured { get; }
    DateTime? LastCheckedAt { get; }
    DateTime? LastSyncedAt { get; }
    string? LastError { get; }

    Task<bool> CheckConnectivityAsync(CancellationToken cancellationToken = default);
    Task<bool> SyncLocalToRemoteAsync(CancellationToken cancellationToken = default);
}
