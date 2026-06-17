using ForensicPlatform.Domain.Common;

namespace ForensicPlatform.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public string? SecondaryColor { get; set; }
    public string TimeZone { get; set; } = "UTC";
    public string Currency { get; set; } = "USD";
    public bool IsActive { get; set; } = true;
    public string? ConfigurationJson { get; set; }
    public Guid? ParentTenantId { get; set; }
    public Tenant? ParentTenant { get; set; }
    public ICollection<Tenant> ChildTenants { get; set; } = [];
}
