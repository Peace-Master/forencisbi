using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.DTOs.Users;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Identity;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Net.Mail;

namespace ForensicPlatform.Infrastructure.Services;

public class UserManagementService(
    ApplicationDbContext db,
    IAuditLogService auditLog,
    ILogger<UserManagementService> logger) : IUserManagementService
{
    private static readonly Dictionary<string, string> RoleDisplayNames = new(StringComparer.Ordinal)
    {
        [SystemRoles.SuperAdministrator] = "Super Administrator",
        [SystemRoles.MinistryAdministrator] = "Ministry Administrator",
        [SystemRoles.AuditorGeneral] = "Auditor General",
        [SystemRoles.MunicipalityAdministrator] = "Municipality Administrator",
        [SystemRoles.FinanceDirector] = "Finance Director",
        [SystemRoles.InternalAuditor] = "Internal Auditor",
        [SystemRoles.ProcurementOfficer] = "Procurement Officer",
        [SystemRoles.PayrollOfficer] = "Payroll Officer",
        [SystemRoles.AuditCommitteeMember] = "Audit Committee Member",
        [SystemRoles.DepartmentManager] = "Department Manager",
        [SystemRoles.ReadOnlyUser] = "Read Only User",
    };

    public async Task<IReadOnlyList<UserListItemDto>> ListUsersAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var users = await db.Users
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId && !u.IsDeleted)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .ToListAsync(cancellationToken);

        return users.Select(MapListItem).ToList();
    }

    public async Task<UserListItemDto?> GetUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await LoadUserAsync(tenantId, userId, cancellationToken);
        return user is null ? null : MapListItem(user);
    }

    public async Task<(UserListItemDto? User, string? Error)> CreateUserAsync(
        Guid tenantId,
        CreateUserRequestDto request,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email))
            return (null, "Email is required.");
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return (null, "Password must be at least 8 characters.");
        if (request.Roles is null || request.Roles.Count == 0)
            return (null, "At least one role is required.");

        var roleValidation = await ValidateRolesAsync(request.Roles, actorUserId, cancellationToken);
        if (roleValidation.Error is not null)
            return (null, roleValidation.Error);

        if (await db.Users.AnyAsync(u => u.TenantId == tenantId && u.Email == email && !u.IsDeleted, cancellationToken))
            return (null, "A user with this email already exists.");

        var user = new ApplicationUser
        {
            TenantId = tenantId,
            Email = email,
            UserName = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            IsActive = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        await ReplaceUserRolesAsync(user.Id, roleValidation.RoleIds!, cancellationToken);
        await db.Entry(user).Collection(u => u.UserRoles).LoadAsync(cancellationToken);
        foreach (var ur in user.UserRoles)
            await db.Entry(ur).Reference(r => r.Role).LoadAsync(cancellationToken);

        await auditLog.LogAsync(
            tenantId,
            actorUserId,
            "UserCreated",
            "ApplicationUser",
            user.Id,
            newValues: System.Text.Json.JsonSerializer.Serialize(new { user.Email, request.Roles }),
            cancellationToken: cancellationToken);

        logger.LogInformation("User {Email} created in tenant {TenantId} by {ActorId}", email, tenantId, actorUserId);
        return (MapListItem(user), null);
    }

    public async Task<(UserListItemDto? User, string? Error)> UpdateUserAsync(
        Guid tenantId,
        Guid userId,
        UpdateUserRequestDto request,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await LoadUserAsync(tenantId, userId, cancellationToken);
        if (user is null)
            return (null, "User not found.");
        if (userId == actorUserId && !request.IsActive)
            return (null, "You cannot deactivate your own account.");

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        var (email, emailError) = NormalizeEmail(request.Email);
        if (emailError is not null)
            return (null, emailError);
        var duplicateError = await EnsureEmailAvailableAsync(tenantId, email!, userId, cancellationToken);
        if (duplicateError is not null)
            return (null, duplicateError);

        user.Email = email!;
        user.UserName = email!;
        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await auditLog.LogAsync(
            tenantId,
            actorUserId,
            "UserUpdated",
            "ApplicationUser",
            userId,
            newValues: System.Text.Json.JsonSerializer.Serialize(new
            {
                user.Email,
                user.FirstName,
                user.LastName,
                user.PhoneNumber,
                user.IsActive
            }),
            cancellationToken: cancellationToken);

        return (MapListItem(user), null);
    }

    public async Task<(UserListItemDto? User, string? Error)> AssignRolesAsync(
        Guid tenantId,
        Guid userId,
        AssignUserRolesRequestDto request,
        IReadOnlyList<string> actorRoles,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await LoadUserAsync(tenantId, userId, cancellationToken);
        if (user is null)
            return (null, "User not found.");
        if (request.Roles is null || request.Roles.Count == 0)
            return (null, "At least one role is required.");

        foreach (var role in request.Roles)
        {
            if (!UserAccess.CanAssignRole(new ActorRoleContext(actorRoles), role))
                return (null, $"You are not permitted to assign the {DisplayRole(role)} role.");
        }

        var roleValidation = await ValidateRolesAsync(request.Roles, actorUserId, cancellationToken, actorRoles);
        if (roleValidation.Error is not null)
            return (null, roleValidation.Error);

        var oldRoles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        await ReplaceUserRolesAsync(user.Id, roleValidation.RoleIds!, cancellationToken);
        await db.Entry(user).Collection(u => u.UserRoles).LoadAsync(cancellationToken);
        foreach (var ur in user.UserRoles)
            await db.Entry(ur).Reference(r => r.Role).LoadAsync(cancellationToken);

        await auditLog.LogAsync(
            tenantId,
            actorUserId,
            "UserRolesUpdated",
            "ApplicationUser",
            userId,
            oldValues: System.Text.Json.JsonSerializer.Serialize(new { roles = oldRoles }),
            newValues: System.Text.Json.JsonSerializer.Serialize(new { roles = request.Roles }),
            cancellationToken: cancellationToken);

        return (MapListItem(user), null);
    }

    public async Task<(bool Success, string? Error)> DeactivateUserAsync(
        Guid tenantId,
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (userId == actorUserId)
            return (false, "You cannot deactivate your own account.");

        var user = await LoadUserAsync(tenantId, userId, cancellationToken);
        if (user is null)
            return (false, "User not found.");

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        await auditLog.LogAsync(
            tenantId,
            actorUserId,
            "UserDeactivated",
            "ApplicationUser",
            userId,
            cancellationToken: cancellationToken);

        return (true, null);
    }

    public async Task<ProfileDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);

        return user is null ? null : MapProfile(user);
    }

    public async Task<(ProfileDto? Profile, string? Error)> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);
        if (user is null)
            return (null, "User not found.");

        var (email, emailError) = NormalizeEmail(request.Email);
        if (emailError is not null)
            return (null, emailError);
        var duplicateError = await EnsureEmailAvailableAsync(user.TenantId, email!, userId, cancellationToken);
        if (duplicateError is not null)
            return (null, duplicateError);

        var oldEmail = user.Email;
        user.Email = email!;
        user.UserName = email!;
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        await auditLog.LogAsync(
            user.TenantId,
            userId,
            "ProfileUpdated",
            "ApplicationUser",
            userId,
            oldValues: System.Text.Json.JsonSerializer.Serialize(new { email = oldEmail }),
            newValues: System.Text.Json.JsonSerializer.Serialize(new { email = user.Email }),
            cancellationToken: cancellationToken);

        return (MapProfile(user), null);
    }

    public async Task<(bool Success, string? Error)> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, cancellationToken);
        if (user is null)
            return (false, "User not found.");
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            return (false, "Current password is incorrect.");
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            return (false, "New password must be at least 8 characters.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        await auditLog.LogAsync(
            user.TenantId,
            userId,
            "PasswordChanged",
            "ApplicationUser",
            userId,
            cancellationToken: cancellationToken);

        return (true, null);
    }

    public IReadOnlyList<RoleOptionDto> ListRoleOptions() =>
        SystemRoles.All
            .Select(r => new RoleOptionDto(r, $"{DisplayRole(r)} system role", DisplayRole(r)))
            .ToList();

    private async Task<ApplicationUser?> LoadUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken) =>
        await db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted, cancellationToken);

    private async Task ReplaceUserRolesAsync(Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken cancellationToken)
    {
        var existing = await db.UserRoles.Where(ur => ur.UserId == userId).ToListAsync(cancellationToken);
        db.UserRoles.RemoveRange(existing);
        foreach (var roleId in roleIds.Distinct())
        {
            db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<(IReadOnlyList<Guid>? RoleIds, string? Error)> ValidateRolesAsync(
        IReadOnlyList<string> roleNames,
        Guid actorUserId,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? actorRoles = null)
    {
        actorRoles ??= await db.UserRoles
            .Where(ur => ur.UserId == actorUserId)
            .Include(ur => ur.Role)
            .Select(ur => ur.Role.Name)
            .ToListAsync(cancellationToken);

        var distinct = roleNames.Distinct(StringComparer.Ordinal).ToList();
        foreach (var role in distinct)
        {
            if (!SystemRoles.All.Contains(role, StringComparer.Ordinal))
                return (null, $"Invalid role: {role}.");
            if (!UserAccess.CanAssignRole(new ActorRoleContext(actorRoles), role))
                return (null, $"You are not permitted to assign the {DisplayRole(role)} role.");
        }

        var roles = await db.Roles.Where(r => distinct.Contains(r.Name)).ToListAsync(cancellationToken);
        if (roles.Count != distinct.Count)
            return (null, "One or more roles could not be found.");

        return (roles.Select(r => r.Id).ToList(), null);
    }

    private static UserListItemDto MapListItem(ApplicationUser user) =>
        new(
            user.Id,
            user.TenantId,
            user.Email,
            user.UserName,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.IsActive,
            user.UserRoles.Select(ur => ur.Role.Name).OrderBy(n => n).ToList(),
            user.LastLoginAt,
            user.CreatedAt);

    private static ProfileDto MapProfile(ApplicationUser user) =>
        new(
            user.Id,
            user.TenantId,
            user.Email,
            user.UserName,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.IsActive,
            user.UserRoles.Select(ur => ur.Role.Name).OrderBy(n => n).ToList(),
            user.LastLoginAt);

    private static string DisplayRole(string role) =>
        RoleDisplayNames.TryGetValue(role, out var label) ? label : role;

    private static (string? Email, string? Error) NormalizeEmail(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return (null, "Email is required.");

        var email = raw.Trim().ToLowerInvariant();
        try
        {
            var address = new MailAddress(email);
            email = address.Address.ToLowerInvariant();
        }
        catch
        {
            return (null, "Invalid email address.");
        }

        return (email, null);
    }

    private async Task<string?> EnsureEmailAvailableAsync(
        Guid tenantId,
        string email,
        Guid? excludeUserId,
        CancellationToken cancellationToken)
    {
        var taken = await db.Users.AnyAsync(
            u => u.TenantId == tenantId
                 && u.Email == email
                 && !u.IsDeleted
                 && (excludeUserId == null || u.Id != excludeUserId),
            cancellationToken);

        return taken ? "A user with this email already exists." : null;
    }

    private sealed class ActorRoleContext(IReadOnlyList<string> roles) : Domain.Interfaces.ICurrentUserService
    {
        public Guid? UserId => null;
        public Guid? TenantId => null;
        public string? Email => null;
        public IReadOnlyList<string> Roles { get; } = roles;
        public bool IsInRole(string role) => Roles.Contains(role);
    }
}
