using ForensicPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ForensicPlatform.Infrastructure.Persistence.Configurations;

public class TransactionFlagConfiguration : IEntityTypeConfiguration<TransactionFlag>
{
    public void Configure(EntityTypeBuilder<TransactionFlag> builder)
    {
        builder.ToTable("transaction_flags");
        builder.HasKey(f => f.Id);
        builder.HasIndex(f => new { f.TenantId, f.PaymentId, f.IsActive });
        builder.HasOne(f => f.Payment).WithMany().HasForeignKey(f => f.PaymentId);
        builder.HasQueryFilter(f => !f.IsDeleted);
    }
}
