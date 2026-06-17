using ForensicPlatform.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ForensicPlatform.Infrastructure.Persistence;

public static class DatabaseConnectionFactory
{
    public static bool IsHybridProvider(IConfiguration configuration) =>
        string.Equals(configuration["DatabaseProvider"], "Hybrid", StringComparison.OrdinalIgnoreCase);

    public static bool IsRemoteConfigured(IConfiguration configuration)
    {
        var supabase = configuration.GetSection(SupabaseSettings.SectionName).Get<SupabaseSettings>();
        if (supabase is null || string.IsNullOrWhiteSpace(supabase.Password))
            return false;

        if (!supabase.UseDirectConnection && !string.IsNullOrWhiteSpace(supabase.PoolerRegion))
            return !string.IsNullOrWhiteSpace(supabase.ProjectRef);

        return !string.IsNullOrWhiteSpace(configuration.GetConnectionString("RemoteConnection"))
               || configuration.GetConnectionString("DefaultConnection")?.Contains("supabase", StringComparison.OrdinalIgnoreCase) == true;
    }

    public static string ResolveLocalConnectionString(IConfiguration configuration)
    {
        var hybrid = configuration.GetSection(HybridDatabaseSettings.SectionName).Get<HybridDatabaseSettings>();
        var path = hybrid?.LocalSqlitePath ?? "forensic_platform_local.db";
        if (!Path.IsPathRooted(path))
            path = Path.Combine(Directory.GetCurrentDirectory(), path);

        return $"Data Source={path}";
    }

    public static string? TryResolveRemoteConnectionString(IConfiguration configuration)
    {
        if (!IsRemoteConfigured(configuration))
            return null;

        var remote = configuration.GetConnectionString("RemoteConnection");
        if (!string.IsNullOrWhiteSpace(remote))
            return remote;

        var supabase = configuration.GetSection(SupabaseSettings.SectionName).Get<SupabaseSettings>();
        if (supabase is not null
            && !supabase.UseDirectConnection
            && !string.IsNullOrWhiteSpace(supabase.PoolerRegion)
            && !string.IsNullOrWhiteSpace(supabase.ProjectRef)
            && !string.IsNullOrWhiteSpace(supabase.Password))
        {
            var prefix = string.IsNullOrWhiteSpace(supabase.PoolerPrefix) ? "aws-0" : supabase.PoolerPrefix.Trim();
            var region = supabase.PoolerRegion.Trim();
            var host = $"{prefix}-{region}.pooler.supabase.com";
            return $"Host={host};Port=5432;Database=postgres;Username=postgres.{supabase.ProjectRef};Password={supabase.Password};SSL Mode=Require;Trust Server Certificate=true";
        }

        if (supabase?.UseDirectConnection == true
            && !string.IsNullOrWhiteSpace(supabase.ProjectRef)
            && !string.IsNullOrWhiteSpace(supabase.Password))
        {
            return $"Host=db.{supabase.ProjectRef}.supabase.co;Port=5432;Database=postgres;Username=postgres;Password={supabase.Password};SSL Mode=Require;Trust Server Certificate=true";
        }

        var defaultConnection = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(defaultConnection)
            && !defaultConnection.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
            return defaultConnection;

        return null;
    }

    public static string ResolveConnectionString(IConfiguration configuration)
    {
        if (IsHybridProvider(configuration))
            return ResolveLocalConnectionString(configuration);

        var provider = configuration["DatabaseProvider"] ?? "Postgres";
        if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            return configuration.GetConnectionString("DefaultConnection")
                ?? ResolveLocalConnectionString(configuration);

        return TryResolveRemoteConnectionString(configuration)
            ?? throw new InvalidOperationException("Remote database is not configured.");
    }

    public static ApplicationDbContext CreateLocalContext(IConfiguration configuration)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(ResolveLocalConnectionString(configuration))
            .Options;
        return new ApplicationDbContext(options);
    }

    public static ApplicationDbContext CreateRemoteContext(IConfiguration configuration)
    {
        var connectionString = TryResolveRemoteConnectionString(configuration)
            ?? throw new InvalidOperationException("Remote database is not configured.");
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new ApplicationDbContext(options);
    }
}
