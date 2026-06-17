using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Infrastructure.DataSources;
using ForensicPlatform.Infrastructure.Services;
namespace ForensicPlatform.Infrastructure.ErpConnectors;

public class SageEvolutionConnector(DirectDatabaseImportConnector databaseConnector) : IErpConnector
{
    public Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default) =>
        databaseConnector.ImportAsync(connection, cancellationToken);
}

public class SapConnector(RestApiImportConnector restApiConnector) : IErpConnector
{
    public Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default) =>
        restApiConnector.ImportAsync(connection, cancellationToken);
}

public class GenericFileConnector(FolderImportConnector folderConnector) : IErpConnector
{
    public Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default) =>
        folderConnector.ImportAsync(connection, cancellationToken);
}

public record DatabaseConnectionConfig(
    string Server,
    string Database,
    string Username,
    string Password,
    string Provider = "SqlServer",
    string? PaymentsTable = "Payments",
    string? VendorsTable = "Vendors");
public record RestApiConnectionConfig(string ApiBaseUrl, string? ApiKey = null, string? Username = null, string? Password = null);
public record FileImportConfig(
    string? FilePath = null,
    string? FolderPath = null,
    string FilePattern = "*.csv",
    string Format = "CSV",
    bool WatchFolder = true,
    bool IsSharedDataFolder = false);
