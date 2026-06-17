using System.Text.Json;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.ErpConnectors;

namespace ForensicPlatform.Infrastructure.ErpConnectors;

public static class ErpConnectionAccess
{
    private static readonly HashSet<string> ManagerRoles =
    [
        SystemRoles.SuperAdministrator,
        SystemRoles.MunicipalityAdministrator,
        SystemRoles.MinistryAdministrator
    ];

    public static bool CanManageErp(ICurrentUserService user) =>
        user.Roles.Any(ManagerRoles.Contains);

    public static bool IsSharedDataFolder(ErpConnection connection)
    {
        if (connection.IntegrationMethod != IntegrationMethod.FileImport)
            return false;

        var config = DeserializeFileConfig(connection.ConnectionConfigJson);
        return config?.IsSharedDataFolder == true;
    }

    public static FileImportConfig? DeserializeFileConfig(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<FileImportConfig>(json);
        }
        catch
        {
            return null;
        }
    }

    public static bool CanManageConnection(ICurrentUserService user, ErpConnection connection) =>
        CanManageErp(user) || !IsSharedDataFolder(connection);
}
