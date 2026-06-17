using ForensicPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ForensicPlatform.Infrastructure.Persistence.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Code).HasMaxLength(50).IsRequired();
        builder.HasIndex(t => t.Code).IsUnique();
        builder.HasQueryFilter(t => !t.IsDeleted);
    }
}

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.UserName).HasMaxLength(256).IsRequired();
        builder.HasIndex(u => new { u.TenantId, u.Email }).IsUnique();
        builder.HasOne(u => u.Tenant).WithMany().HasForeignKey(u => u.TenantId);
        builder.HasQueryFilter(u => !u.IsDeleted);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.HasIndex(p => new { p.TenantId, p.PaymentNumber });
        builder.HasIndex(p => new { p.TenantId, p.InvoiceNumber });
        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}

public class ForensicAlertConfiguration : IEntityTypeConfiguration<ForensicAlert>
{
    public void Configure(EntityTypeBuilder<ForensicAlert> builder)
    {
        builder.ToTable("forensic_alerts");
        builder.HasKey(a => a.Id);
        builder.HasIndex(a => new { a.TenantId, a.Severity, a.IsResolved });
        builder.HasQueryFilter(a => !a.IsDeleted);
    }
}

public class InvestigationCaseConfiguration : IEntityTypeConfiguration<InvestigationCase>
{
    public void Configure(EntityTypeBuilder<InvestigationCase> builder)
    {
        builder.ToTable("investigation_cases");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.CaseNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(c => new { c.TenantId, c.CaseNumber }).IsUnique();
        builder.HasQueryFilter(c => !c.IsDeleted);
    }
}
