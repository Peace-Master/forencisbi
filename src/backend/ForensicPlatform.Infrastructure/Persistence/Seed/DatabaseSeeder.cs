using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Infrastructure.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.Tenants.AnyAsync()) return;

        var tenant = new Tenant
        {
            Name = "Demo Municipality",
            Code = "DEMO-MUN",
            PrimaryColor = "#1565C0",
            SecondaryColor = "#0D47A1",
            Currency = "USD",
            IsActive = true
        };
        db.Tenants.Add(tenant);

        foreach (var roleName in SystemRoles.All)
        {
            db.Roles.Add(new Role { Name = roleName, Description = $"{roleName} system role" });
        }
        await db.SaveChangesAsync();

        var adminRole = await db.Roles.FirstAsync(r => r.Name == SystemRoles.SuperAdministrator);
        var adminUser = new ApplicationUser
        {
            TenantId = tenant.Id,
            Email = "admin@forensic.local",
            UserName = "admin@forensic.local",
            FirstName = "System",
            LastName = "Administrator",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123456"),
            IsActive = true
        };
        db.Users.Add(adminUser);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new UserRole { UserId = adminUser.Id, RoleId = adminRole.Id });

        await db.SaveChangesAsync();
    }
}
