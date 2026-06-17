namespace ForensicPlatform.Infrastructure.Configuration;

public class HybridDatabaseSettings
{
    public const string SectionName = "HybridDatabase";

    public bool Enabled { get; set; } = true;
    public string LocalSqlitePath { get; set; } = "forensic_platform_local.db";
    public int ConnectivityCheckSeconds { get; set; } = 30;
    public bool SyncOnReconnect { get; set; } = true;
}
