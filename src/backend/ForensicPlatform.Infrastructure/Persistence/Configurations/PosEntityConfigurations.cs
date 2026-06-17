using ForensicPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ForensicPlatform.Infrastructure.Persistence.Configurations;

public class PosTransactionConfiguration : IEntityTypeConfiguration<PosTransaction>
{
    public void Configure(EntityTypeBuilder<PosTransaction> builder)
    {
        builder.ToTable("pos_transactions");
        builder.HasKey(t => t.Id);
        builder.HasIndex(t => new { t.TenantId, t.TransactionNumber });
        builder.HasIndex(t => new { t.TenantId, t.CashierId, t.ProcessedAt });
        builder.HasIndex(t => new { t.TenantId, t.CustomerId, t.ProcessedAt });
        builder.Property(t => t.Amount).HasPrecision(18, 2);
        builder.Property(t => t.SubTotal).HasPrecision(18, 2);
        builder.Property(t => t.DiscountAmount).HasPrecision(18, 2);
        builder.Property(t => t.DiscountPercent).HasPrecision(8, 2);
        builder.Property(t => t.CashAmount).HasPrecision(18, 2);
        builder.HasQueryFilter(t => !t.IsDeleted);
    }
}

public class PosFraudAlertConfiguration : IEntityTypeConfiguration<PosFraudAlert>
{
    public void Configure(EntityTypeBuilder<PosFraudAlert> builder)
    {
        builder.ToTable("pos_fraud_alerts");
        builder.HasKey(a => a.Id);
        builder.HasIndex(a => new { a.TenantId, a.IsResolved, a.CreatedAt });
        builder.HasOne(a => a.Transaction)
            .WithMany()
            .HasForeignKey(a => a.PosTransactionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(a => !a.IsDeleted);
    }
}

public class PosStoreSettingsConfiguration : IEntityTypeConfiguration<PosStoreSettings>
{
    public void Configure(EntityTypeBuilder<PosStoreSettings> builder)
    {
        builder.ToTable("pos_store_settings");
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.TenantId).IsUnique();
        builder.Property(s => s.MaxDiscountPercent).HasPrecision(8, 2);
        builder.Property(s => s.LargeCashThreshold).HasPrecision(18, 2);
        builder.Property(s => s.HighValueThreshold).HasPrecision(18, 2);
        builder.Property(s => s.UnusualAmountMultiplier).HasPrecision(8, 2);
        builder.HasQueryFilter(s => !s.IsDeleted);
    }
}

public class PosCashierLoginConfiguration : IEntityTypeConfiguration<PosCashierLogin>
{
    public void Configure(EntityTypeBuilder<PosCashierLogin> builder)
    {
        builder.ToTable("pos_cashier_logins");
        builder.HasKey(l => l.Id);
        builder.HasIndex(l => new { l.TenantId, l.CashierId, l.IsActive });
        builder.HasQueryFilter(l => !l.IsDeleted);
    }
}
