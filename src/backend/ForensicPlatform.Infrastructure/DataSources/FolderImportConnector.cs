using System.Text.Json;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Infrastructure.ErpConnectors;
using ForensicPlatform.Infrastructure.Persistence.Seed;
using ForensicPlatform.Infrastructure.Services;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.DataSources;

public class FolderImportConnector(
    IThesisDataImporter thesisImporter,
    ILogger<FolderImportConnector> logger) : IErpConnector
{
    public async Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default)
    {
        var config = JsonSerializer.Deserialize<FileImportConfig>(connection.ConnectionConfigJson)
            ?? new FileImportConfig();

        if (!string.IsNullOrWhiteSpace(config.FolderPath) && Directory.Exists(config.FolderPath))
        {
            logger.LogInformation("Importing folder {Folder} for tenant {TenantId}", config.FolderPath, connection.TenantId);
            var result = await thesisImporter.ImportAsync(connection.TenantId, config.FolderPath, clearExisting: false, cancellationToken);
            var processed = result.Payments + result.Vendors + result.PurchaseOrders + result.Budgets + result.Employees;
            return new ImportResult(processed, 0);
        }

        if (!string.IsNullOrWhiteSpace(config.FilePath) && File.Exists(config.FilePath))
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "forensic-file-import", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var dest = Path.Combine(tempDir, Path.GetFileName(config.FilePath));
                File.Copy(config.FilePath, dest, overwrite: true);
                var result = await thesisImporter.ImportAsync(connection.TenantId, tempDir, clearExisting: false, cancellationToken);
                return new ImportResult(result.Payments, 0);
            }
            finally
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { /* best effort */ }
            }
        }

        logger.LogWarning("Folder/file import path not found for connection {ConnectionId}", connection.Id);
        return new ImportResult(0, 0);
    }
}
