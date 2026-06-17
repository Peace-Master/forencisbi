using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;

namespace ForensicPlatform.Infrastructure.Identity;

public static class UserAccess
{
    private static readonly HashSet<string> AdminRoles =
    [
        SystemRoles.SuperAdministrator,
        SystemRoles.MunicipalityAdministrator,
        SystemRoles.MinistryAdministrator
    ];

    public static bool CanManageUsers(ICurrentUserService user) =>
        user.Roles.Any(AdminRoles.Contains);

    public static bool CanAssignRole(ICurrentUserService actor, string roleName)
    {
        if (roleName == SystemRoles.SuperAdministrator)
            return actor.IsInRole(SystemRoles.SuperAdministrator);

        return CanManageUsers(actor);
    }
}
