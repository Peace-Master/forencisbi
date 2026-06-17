using System.Data;
using System.Data.Common;
using System.Text.Json;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Infrastructure.ErpConnectors;
using ForensicPlatform.Infrastructure.Services;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ForensicPlatform.Infrastructure.DataSources;

public class DirectDatabaseImportConnector(ApplicationDbContext db, ILogger<DirectDatabaseImportConnector> logger) : IErpConnector
{
    public async Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default)
    {
        var config = JsonSerializer.Deserialize<DatabaseConnectionConfig>(connection.ConnectionConfigJson)
            ?? throw new InvalidOperationException("Invalid database connection configuration.");

        var processed = 0;
        var failed = 0;

        try
        {
            await using var conn = CreateConnection(config);
            await conn.OpenAsync(cancellationToken);

            processed += await ImportPaymentsAsync(connection, conn, config, cancellationToken);
            processed += await ImportVendorsAsync(connection, conn, config, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Live database import failed for connection {ConnectionId}", connection.Id);
            failed++;
        }

        return new ImportResult(processed, failed);
    }

    private static DbConnection CreateConnection(DatabaseConnectionConfig config)
    {
        if (string.Equals(config.Provider, "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = config.Server,
                Database = config.Database,
                Username = config.Username,
                Password = config.Password
            };
            return new NpgsqlConnection(builder.ConnectionString);
        }

        var sql = new SqlConnectionStringBuilder
        {
            DataSource = config.Server,
            InitialCatalog = config.Database,
            UserID = config.Username,
            Password = config.Password,
            TrustServerCertificate = true
        };
        return new SqlConnection(sql.ConnectionString);
    }

    private async Task<int> ImportPaymentsAsync(
        ErpConnection connection, DbConnection conn, DatabaseConnectionConfig config, CancellationToken cancellationToken)
    {
        var table = config.PaymentsTable ?? "Payments";
        var sql = $"SELECT TOP 500 PaymentNumber, InvoiceNumber, Amount, PaymentDate, VendorName FROM {table} ORDER BY PaymentDate DESC";
        if (string.Equals(config.Provider, "Postgres", StringComparison.OrdinalIgnoreCase))
            sql = $"SELECT PaymentNumber, InvoiceNumber, Amount, PaymentDate, VendorName FROM {table} ORDER BY PaymentDate DESC LIMIT 500";

        return await ImportRowsAsync(connection, conn, sql, reader =>
        {
            db.Payments.Add(new Payment
            {
                TenantId = connection.TenantId,
                PaymentNumber = reader.GetString(0),
                InvoiceNumber = reader.IsDBNull(1) ? null : reader.GetString(1),
                Amount = reader.GetDecimal(2),
                PaymentDate = reader.GetDateTime(3),
                VendorName = reader.IsDBNull(4) ? null : reader.GetString(4),
                SourceSystem = connection.ConnectorType.ToString()
            });
        }, cancellationToken);
    }

    private async Task<int> ImportVendorsAsync(
        ErpConnection connection, DbConnection conn, DatabaseConnectionConfig config, CancellationToken cancellationToken)
    {
        var table = config.VendorsTable ?? "Vendors";
        var sql = $"SELECT TOP 200 VendorCode, Name FROM {table}";
        if (string.Equals(config.Provider, "Postgres", StringComparison.OrdinalIgnoreCase))
            sql = $"SELECT VendorCode, Name FROM {table} LIMIT 200";

        return await ImportRowsAsync(connection, conn, sql, reader =>
        {
            db.Vendors.Add(new Vendor
            {
                TenantId = connection.TenantId,
                VendorCode = reader.GetString(0),
                Name = reader.GetString(1)
            });
        }, cancellationToken);
    }

    private static async Task<int> ImportRowsAsync(
        ErpConnection connection,
        DbConnection conn,
        string sql,
        Action<IDataReader> mapRow,
        CancellationToken cancellationToken)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        var count = 0;
        while (await reader.ReadAsync(cancellationToken))
        {
            mapRow(reader);
            count++;
        }
        return count;
    }
}
