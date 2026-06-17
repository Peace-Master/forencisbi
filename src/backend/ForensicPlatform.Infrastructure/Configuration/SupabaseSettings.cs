namespace ForensicPlatform.Infrastructure.Configuration;

public class SupabaseSettings
{
    public const string SectionName = "Supabase";

    public string ProjectRef { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// AWS region from Supabase dashboard (Connect → Session pooler), e.g. eu-central-1.
    /// Required on IPv4-only networks because the direct db.*.supabase.co host is IPv6-only.
    /// </summary>
    public string? PoolerRegion { get; set; }

    /// <summary>aws-0 or aws-1 — shown in the Supabase session pooler connection string.</summary>
    public string PoolerPrefix { get; set; } = "aws-0";

    public bool UseDirectConnection { get; set; }
}
