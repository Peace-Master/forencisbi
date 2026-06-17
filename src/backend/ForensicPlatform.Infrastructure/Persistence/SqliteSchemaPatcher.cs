using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Infrastructure.Persistence;

public static class SqliteSchemaPatcher
{
    public static async Task ApplyAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsSqlite())
            return;

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS transaction_flags (
                Id TEXT NOT NULL PRIMARY KEY,
                TenantId TEXT NOT NULL,
                PaymentId TEXT NOT NULL,
                Reason TEXT NOT NULL,
                Source INTEGER NOT NULL,
                EngineType INTEGER NULL,
                FlaggedByUserId TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                FlaggedAt TEXT NOT NULL,
                ClearedAt TEXT NULL,
                ClearedByUserId TEXT NULL,
                AlertId TEXT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY(PaymentId) REFERENCES payments(Id)
            );
            """, cancellationToken);

        await EnsurePaymentColumnAsync(db, "IsFlagged", "INTEGER NOT NULL DEFAULT 0", cancellationToken);
        await EnsurePaymentColumnAsync(db, "FlagReason", "TEXT NULL", cancellationToken);
        await EnsurePaymentColumnAsync(db, "FlaggedAt", "TEXT NULL", cancellationToken);
        await EnsurePaymentColumnAsync(db, "FlagSource", "INTEGER NULL", cancellationToken);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS pos_transactions (
                Id TEXT NOT NULL PRIMARY KEY,
                TenantId TEXT NOT NULL,
                TransactionNumber TEXT NOT NULL,
                CashierId TEXT NOT NULL,
                CashierName TEXT NOT NULL,
                CustomerId TEXT NULL,
                CustomerName TEXT NULL,
                Kind INTEGER NOT NULL DEFAULT 0,
                Amount REAL NOT NULL DEFAULT 0,
                SubTotal REAL NOT NULL DEFAULT 0,
                DiscountAmount REAL NOT NULL DEFAULT 0,
                DiscountPercent REAL NOT NULL DEFAULT 0,
                IsManualDiscount INTEGER NOT NULL DEFAULT 0,
                ManualPriceOverrideCount INTEGER NOT NULL DEFAULT 0,
                PaymentMethod INTEGER NOT NULL DEFAULT 0,
                CashAmount REAL NOT NULL DEFAULT 0,
                PaymentFailureCount INTEGER NOT NULL DEFAULT 0,
                ProcessingDurationSeconds INTEGER NOT NULL DEFAULT 0,
                DeviceId TEXT NULL,
                LoginLocation TEXT NULL,
                ItemsJson TEXT NOT NULL DEFAULT '[]',
                ItemFingerprint TEXT NULL,
                ProcessedAt TEXT NOT NULL,
                FraudScore INTEGER NOT NULL DEFAULT 0,
                RiskLevel INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0
            );
            """, cancellationToken);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS pos_fraud_alerts (
                Id TEXT NOT NULL PRIMARY KEY,
                TenantId TEXT NOT NULL,
                PosTransactionId TEXT NOT NULL,
                FraudScore INTEGER NOT NULL DEFAULT 0,
                RiskLevel INTEGER NOT NULL DEFAULT 0,
                ReasonsJson TEXT NOT NULL DEFAULT '[]',
                Recommendation TEXT NOT NULL DEFAULT '',
                IsReviewed INTEGER NOT NULL DEFAULT 0,
                ReviewedByUserId TEXT NULL,
                ReviewedAt TEXT NULL,
                IsResolved INTEGER NOT NULL DEFAULT 0,
                ResolvedByUserId TEXT NULL,
                ResolvedAt TEXT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY(PosTransactionId) REFERENCES pos_transactions(Id)
            );
            """, cancellationToken);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS pos_store_settings (
                Id TEXT NOT NULL PRIMARY KEY,
                TenantId TEXT NOT NULL,
                MaxDiscountPercent REAL NOT NULL DEFAULT 15,
                BusinessOpenTime TEXT NOT NULL DEFAULT '08:00:00',
                BusinessCloseTime TEXT NOT NULL DEFAULT '18:00:00',
                LargeCashThreshold REAL NOT NULL DEFAULT 5000,
                HighValueThreshold REAL NOT NULL DEFAULT 10000,
                UnusualAmountMultiplier REAL NOT NULL DEFAULT 3,
                RefundWindowMinutes INTEGER NOT NULL DEFAULT 60,
                MaxRefundsInWindow INTEGER NOT NULL DEFAULT 3,
                VoidWindowHours INTEGER NOT NULL DEFAULT 4,
                MaxVoidsInWindow INTEGER NOT NULL DEFAULT 5,
                PriceOverrideWindowHours INTEGER NOT NULL DEFAULT 24,
                MaxPriceOverridesInWindow INTEGER NOT NULL DEFAULT 5,
                DuplicateWindowMinutes INTEGER NOT NULL DEFAULT 5,
                FailedPaymentThreshold INTEGER NOT NULL DEFAULT 3,
                RapidWindowMinutes INTEGER NOT NULL DEFAULT 10,
                RapidTransactionCount INTEGER NOT NULL DEFAULT 15,
                RapidMaxAvgSeconds INTEGER NOT NULL DEFAULT 30,
                RepeatedCustomerWindowHours INTEGER NOT NULL DEFAULT 24,
                RepeatedCustomerCount INTEGER NOT NULL DEFAULT 3,
                NoSaleDrawerWindowHours INTEGER NOT NULL DEFAULT 4,
                MaxNoSaleDrawerOpens INTEGER NOT NULL DEFAULT 3,
                MaxSimultaneousLoginDevices INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0
            );
            """, cancellationToken);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS pos_cashier_logins (
                Id TEXT NOT NULL PRIMARY KEY,
                TenantId TEXT NOT NULL,
                CashierId TEXT NOT NULL,
                CashierName TEXT NOT NULL,
                DeviceId TEXT NOT NULL,
                Location TEXT NULL,
                LoggedInAt TEXT NOT NULL,
                LoggedOutAt TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0
            );
            """, cancellationToken);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS SyncScheduleConfigs (
                Id TEXT NOT NULL PRIMARY KEY,
                TenantId TEXT NOT NULL,
                ErpConnectionId TEXT NOT NULL,
                Schedule INTEGER NOT NULL DEFAULT 3,
                IsEnabled INTEGER NOT NULL DEFAULT 1,
                LastRunAt TEXT NULL,
                NextRunAt TEXT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0
            );
            """, cancellationToken);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS sync_job_runs (
                Id TEXT NOT NULL PRIMARY KEY,
                TenantId TEXT NOT NULL,
                ErpConnectionId TEXT NOT NULL,
                Status INTEGER NOT NULL DEFAULT 0,
                TriggeredBy INTEGER NOT NULL DEFAULT 0,
                RecordsImported INTEGER NOT NULL DEFAULT 0,
                RecordsFailed INTEGER NOT NULL DEFAULT 0,
                TablesProcessed INTEGER NOT NULL DEFAULT 0,
                DataQualityScore REAL NOT NULL DEFAULT 0,
                IntegrationHealthScore REAL NOT NULL DEFAULT 0,
                StartedAt TEXT NOT NULL,
                CompletedAt TEXT NULL,
                ErrorSummary TEXT NULL,
                DetailsJson TEXT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0
            );
            """, cancellationToken);
    }

    private static async Task EnsurePaymentColumnAsync(
        ApplicationDbContext db, string column, string definition, CancellationToken cancellationToken)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync($"ALTER TABLE payments ADD COLUMN {column} {definition};", cancellationToken);
        }
        catch
        {
            // Column already exists.
        }
    }
}
