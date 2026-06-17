using ForensicPlatform.Domain.Entities.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ForensicPlatform.Infrastructure.Persistence.Configurations;

public class OdbcConnectionProfileConfiguration : IEntityTypeConfiguration<OdbcConnectionProfile>
{
    public void Configure(EntityTypeBuilder<OdbcConnectionProfile> builder)
    {
        builder.ToTable("odbc_connection_profiles");
        builder.HasIndex(x => x.ErpConnectionId).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class TableMappingConfiguration : IEntityTypeConfiguration<TableMapping>
{
    public void Configure(EntityTypeBuilder<TableMapping> builder)
    {
        builder.ToTable("table_mappings");
        builder.HasIndex(x => new { x.ErpConnectionId, x.DataModule });
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class SyncJobRunConfiguration : IEntityTypeConfiguration<SyncJobRun>
{
    public void Configure(EntityTypeBuilder<SyncJobRun> builder)
    {
        builder.ToTable("sync_job_runs");
        builder.HasIndex(x => new { x.ErpConnectionId, x.StartedAt });
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public class IntegrationHealthSnapshotConfiguration : IEntityTypeConfiguration<IntegrationHealthSnapshot>
{
    public void Configure(EntityTypeBuilder<IntegrationHealthSnapshot> builder)
    {
        builder.ToTable("integration_health_snapshots");
        builder.HasIndex(x => x.ErpConnectionId).IsUnique();
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}
