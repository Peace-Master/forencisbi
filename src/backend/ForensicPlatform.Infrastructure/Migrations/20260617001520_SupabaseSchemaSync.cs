using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForensicPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SupabaseSchemaSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FlagReason",
                table: "payments",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FlagSource",
                table: "payments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FlaggedAt",
                table: "payments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFlagged",
                table: "payments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "integration_health_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ErpConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsConnected = table.Column<bool>(type: "boolean", nullable: false),
                    LastSyncAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TotalRecordsImported = table.Column<int>(type: "integer", nullable: false),
                    TotalRecordsFailed = table.Column<int>(type: "integer", nullable: false),
                    DataQualityScore = table.Column<decimal>(type: "numeric", nullable: false),
                    IntegrationHealthScore = table.Column<decimal>(type: "numeric", nullable: false),
                    StatusMessage = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_integration_health_snapshots", x => x.Id);
                    table.ForeignKey(
                        name: "FK_integration_health_snapshots_ErpConnections_ErpConnectionId",
                        column: x => x.ErpConnectionId,
                        principalTable: "ErpConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "odbc_connection_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ErpConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServerName = table.Column<string>(type: "text", nullable: false),
                    DatabaseName = table.Column<string>(type: "text", nullable: false),
                    Port = table.Column<int>(type: "integer", nullable: false),
                    DriverType = table.Column<int>(type: "integer", nullable: false),
                    Dsn = table.Column<string>(type: "text", nullable: true),
                    UseDsn = table.Column<bool>(type: "boolean", nullable: false),
                    UseSsl = table.Column<bool>(type: "boolean", nullable: false),
                    ReadOnly = table.Column<bool>(type: "boolean", nullable: false),
                    PoolSize = table.Column<int>(type: "integer", nullable: false),
                    EncryptedUsername = table.Column<string>(type: "text", nullable: false),
                    EncryptedPassword = table.Column<string>(type: "text", nullable: false),
                    AllowedIpRanges = table.Column<string>(type: "text", nullable: true),
                    LastTestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastTestStatus = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_odbc_connection_profiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_odbc_connection_profiles_ErpConnections_ErpConnectionId",
                        column: x => x.ErpConnectionId,
                        principalTable: "ErpConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pos_cashier_logins",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashierId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashierName = table.Column<string>(type: "text", nullable: false),
                    DeviceId = table.Column<string>(type: "text", nullable: false),
                    Location = table.Column<string>(type: "text", nullable: true),
                    LoggedInAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LoggedOutAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pos_cashier_logins", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pos_store_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaxDiscountPercent = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    BusinessOpenTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    BusinessCloseTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    LargeCashThreshold = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    HighValueThreshold = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    UnusualAmountMultiplier = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    RefundWindowMinutes = table.Column<int>(type: "integer", nullable: false),
                    MaxRefundsInWindow = table.Column<int>(type: "integer", nullable: false),
                    VoidWindowHours = table.Column<int>(type: "integer", nullable: false),
                    MaxVoidsInWindow = table.Column<int>(type: "integer", nullable: false),
                    PriceOverrideWindowHours = table.Column<int>(type: "integer", nullable: false),
                    MaxPriceOverridesInWindow = table.Column<int>(type: "integer", nullable: false),
                    DuplicateWindowMinutes = table.Column<int>(type: "integer", nullable: false),
                    FailedPaymentThreshold = table.Column<int>(type: "integer", nullable: false),
                    RapidWindowMinutes = table.Column<int>(type: "integer", nullable: false),
                    RapidTransactionCount = table.Column<int>(type: "integer", nullable: false),
                    RapidMaxAvgSeconds = table.Column<int>(type: "integer", nullable: false),
                    RepeatedCustomerWindowHours = table.Column<int>(type: "integer", nullable: false),
                    RepeatedCustomerCount = table.Column<int>(type: "integer", nullable: false),
                    NoSaleDrawerWindowHours = table.Column<int>(type: "integer", nullable: false),
                    MaxNoSaleDrawerOpens = table.Column<int>(type: "integer", nullable: false),
                    MaxSimultaneousLoginDevices = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pos_store_settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pos_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionNumber = table.Column<string>(type: "text", nullable: false),
                    CashierId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashierName = table.Column<string>(type: "text", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerName = table.Column<string>(type: "text", nullable: true),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    SubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountPercent = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    IsManualDiscount = table.Column<bool>(type: "boolean", nullable: false),
                    ManualPriceOverrideCount = table.Column<int>(type: "integer", nullable: false),
                    PaymentMethod = table.Column<int>(type: "integer", nullable: false),
                    CashAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentFailureCount = table.Column<int>(type: "integer", nullable: false),
                    ProcessingDurationSeconds = table.Column<int>(type: "integer", nullable: false),
                    DeviceId = table.Column<string>(type: "text", nullable: true),
                    LoginLocation = table.Column<string>(type: "text", nullable: true),
                    ItemsJson = table.Column<string>(type: "text", nullable: false),
                    ItemFingerprint = table.Column<string>(type: "text", nullable: true),
                    ProcessedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FraudScore = table.Column<int>(type: "integer", nullable: false),
                    RiskLevel = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pos_transactions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sync_job_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ErpConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    TriggeredBy = table.Column<int>(type: "integer", nullable: false),
                    RecordsImported = table.Column<int>(type: "integer", nullable: false),
                    RecordsFailed = table.Column<int>(type: "integer", nullable: false),
                    TablesProcessed = table.Column<int>(type: "integer", nullable: false),
                    DataQualityScore = table.Column<decimal>(type: "numeric", nullable: false),
                    IntegrationHealthScore = table.Column<decimal>(type: "numeric", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ErrorSummary = table.Column<string>(type: "text", nullable: true),
                    DetailsJson = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sync_job_runs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sync_job_runs_ErpConnections_ErpConnectionId",
                        column: x => x.ErpConnectionId,
                        principalTable: "ErpConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SyncScheduleConfigs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ErpConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Schedule = table.Column<int>(type: "integer", nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LastRunAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextRunAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncScheduleConfigs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SyncScheduleConfigs_ErpConnections_ErpConnectionId",
                        column: x => x.ErpConnectionId,
                        principalTable: "ErpConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "table_mappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ErpConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    DataModule = table.Column<int>(type: "integer", nullable: false),
                    SourceSchema = table.Column<string>(type: "text", nullable: false),
                    SourceTable = table.Column<string>(type: "text", nullable: false),
                    TargetEntity = table.Column<string>(type: "text", nullable: false),
                    FieldMappingsJson = table.Column<string>(type: "text", nullable: false),
                    IncrementalColumn = table.Column<string>(type: "text", nullable: true),
                    LastWatermark = table.Column<string>(type: "text", nullable: true),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CdcEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_table_mappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_table_mappings_ErpConnections_ErpConnectionId",
                        column: x => x.ErpConnectionId,
                        principalTable: "ErpConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "transaction_flags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    EngineType = table.Column<int>(type: "integer", nullable: true),
                    FlaggedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    FlaggedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ClearedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClearedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    AlertId = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transaction_flags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_transaction_flags_payments_PaymentId",
                        column: x => x.PaymentId,
                        principalTable: "payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pos_fraud_alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    PosTransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FraudScore = table.Column<int>(type: "integer", nullable: false),
                    RiskLevel = table.Column<int>(type: "integer", nullable: false),
                    ReasonsJson = table.Column<string>(type: "text", nullable: false),
                    Recommendation = table.Column<string>(type: "text", nullable: false),
                    IsReviewed = table.Column<bool>(type: "boolean", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsResolved = table.Column<bool>(type: "boolean", nullable: false),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pos_fraud_alerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pos_fraud_alerts_pos_transactions_PosTransactionId",
                        column: x => x.PosTransactionId,
                        principalTable: "pos_transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_integration_health_snapshots_ErpConnectionId",
                table: "integration_health_snapshots",
                column: "ErpConnectionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_odbc_connection_profiles_ErpConnectionId",
                table: "odbc_connection_profiles",
                column: "ErpConnectionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pos_cashier_logins_TenantId_CashierId_IsActive",
                table: "pos_cashier_logins",
                columns: new[] { "TenantId", "CashierId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_pos_fraud_alerts_PosTransactionId",
                table: "pos_fraud_alerts",
                column: "PosTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_pos_fraud_alerts_TenantId_IsResolved_CreatedAt",
                table: "pos_fraud_alerts",
                columns: new[] { "TenantId", "IsResolved", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_pos_store_settings_TenantId",
                table: "pos_store_settings",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pos_transactions_TenantId_CashierId_ProcessedAt",
                table: "pos_transactions",
                columns: new[] { "TenantId", "CashierId", "ProcessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_pos_transactions_TenantId_CustomerId_ProcessedAt",
                table: "pos_transactions",
                columns: new[] { "TenantId", "CustomerId", "ProcessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_pos_transactions_TenantId_TransactionNumber",
                table: "pos_transactions",
                columns: new[] { "TenantId", "TransactionNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_sync_job_runs_ErpConnectionId_StartedAt",
                table: "sync_job_runs",
                columns: new[] { "ErpConnectionId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SyncScheduleConfigs_ErpConnectionId",
                table: "SyncScheduleConfigs",
                column: "ErpConnectionId");

            migrationBuilder.CreateIndex(
                name: "IX_table_mappings_ErpConnectionId_DataModule",
                table: "table_mappings",
                columns: new[] { "ErpConnectionId", "DataModule" });

            migrationBuilder.CreateIndex(
                name: "IX_transaction_flags_PaymentId",
                table: "transaction_flags",
                column: "PaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_transaction_flags_TenantId_PaymentId_IsActive",
                table: "transaction_flags",
                columns: new[] { "TenantId", "PaymentId", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "integration_health_snapshots");

            migrationBuilder.DropTable(
                name: "odbc_connection_profiles");

            migrationBuilder.DropTable(
                name: "pos_cashier_logins");

            migrationBuilder.DropTable(
                name: "pos_fraud_alerts");

            migrationBuilder.DropTable(
                name: "pos_store_settings");

            migrationBuilder.DropTable(
                name: "sync_job_runs");

            migrationBuilder.DropTable(
                name: "SyncScheduleConfigs");

            migrationBuilder.DropTable(
                name: "table_mappings");

            migrationBuilder.DropTable(
                name: "transaction_flags");

            migrationBuilder.DropTable(
                name: "pos_transactions");

            migrationBuilder.DropColumn(
                name: "FlagReason",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "FlagSource",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "FlaggedAt",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "IsFlagged",
                table: "payments");
        }
    }
}
