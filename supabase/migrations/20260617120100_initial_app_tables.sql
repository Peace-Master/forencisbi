CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;


DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "AnalyticsRuns" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "EngineType" integer NOT NULL,
        "Status" text NOT NULL,
        "FindingsCount" integer NOT NULL,
        "StartedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        "ResultSummaryJson" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_AnalyticsRuns" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "AuditLogs" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "UserId" uuid,
        "Action" text NOT NULL,
        "EntityType" text NOT NULL,
        "EntityId" uuid,
        "OldValues" text,
        "NewValues" text,
        "IpAddress" text,
        "UserAgent" text,
        "Timestamp" timestamp with time zone NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_AuditLogs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "Budgets" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "BudgetCode" text NOT NULL,
        "Department" text NOT NULL,
        "FiscalYear" text NOT NULL,
        "AllocatedAmount" numeric NOT NULL,
        "SpentAmount" numeric NOT NULL,
        "CommittedAmount" numeric NOT NULL,
        "CostCenter" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Budgets" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "Employees" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "EmployeeNumber" text NOT NULL,
        "FirstName" text NOT NULL,
        "LastName" text NOT NULL,
        "NationalId" text,
        "Department" text,
        "BankAccount" text,
        "Salary" numeric,
        "IsActive" boolean NOT NULL,
        "ExternalId" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Employees" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "ErpConnections" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Name" text NOT NULL,
        "ConnectorType" integer NOT NULL,
        "IntegrationMethod" integer NOT NULL,
        "Schedule" integer NOT NULL,
        "ConnectionConfigJson" text NOT NULL,
        "IsActive" boolean NOT NULL,
        "LastSyncAt" timestamp with time zone,
        "LastSyncStatus" text,
        "LastSyncError" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ErpConnections" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE investigation_cases (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "CaseNumber" character varying(50) NOT NULL,
        "Title" text NOT NULL,
        "Description" text NOT NULL,
        "Status" integer NOT NULL,
        "Priority" integer NOT NULL,
        "AssignedToUserId" uuid,
        "CreatedByUserId" uuid,
        "ClosedAt" timestamp with time zone,
        "Findings" text,
        "Recommendations" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_investigation_cases" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "Permissions" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Module" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Permissions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "Roles" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Description" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Roles" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE tenants (
        "Id" uuid NOT NULL,
        "Name" character varying(200) NOT NULL,
        "Code" character varying(50) NOT NULL,
        "LogoUrl" text,
        "PrimaryColor" text,
        "SecondaryColor" text,
        "TimeZone" text NOT NULL,
        "Currency" text NOT NULL,
        "IsActive" boolean NOT NULL,
        "ConfigurationJson" text,
        "ParentTenantId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_tenants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_tenants_tenants_ParentTenantId" FOREIGN KEY ("ParentTenantId") REFERENCES tenants ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "Vendors" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "VendorCode" text NOT NULL,
        "Name" text NOT NULL,
        "TaxNumber" text,
        "RegistrationNumber" text,
        "ContactEmail" text,
        "ContactPhone" text,
        "Address" text,
        "IsBlacklisted" boolean NOT NULL,
        "IsSuspended" boolean NOT NULL,
        "IsRelatedParty" boolean NOT NULL,
        "RiskScore" numeric,
        "BankAccount" text,
        "ExternalId" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_Vendors" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "PayrollRecords" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "EmployeeId" uuid NOT NULL,
        "PayPeriod" text NOT NULL,
        "GrossPay" numeric NOT NULL,
        "NetPay" numeric NOT NULL,
        "AdjustmentAmount" numeric,
        "BankAccount" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_PayrollRecords" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PayrollRecords_Employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "ImportJobs" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ErpConnectionId" uuid NOT NULL,
        "JobType" text NOT NULL,
        "Status" text NOT NULL,
        "RecordsProcessed" integer NOT NULL,
        "RecordsFailed" integer NOT NULL,
        "StartedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        "ErrorMessage" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_ImportJobs" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ImportJobs_ErpConnections_ErpConnectionId" FOREIGN KEY ("ErpConnectionId") REFERENCES "ErpConnections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "CaseAttachments" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "CaseId" uuid NOT NULL,
        "FileName" text NOT NULL,
        "StoragePath" text NOT NULL,
        "ContentType" text NOT NULL,
        "FileSize" bigint NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_CaseAttachments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CaseAttachments_investigation_cases_CaseId" FOREIGN KEY ("CaseId") REFERENCES investigation_cases ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "CaseNotes" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "CaseId" uuid NOT NULL,
        "AuthorUserId" uuid NOT NULL,
        "Content" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_CaseNotes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CaseNotes_investigation_cases_CaseId" FOREIGN KEY ("CaseId") REFERENCES investigation_cases ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE forensic_alerts (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "EngineType" integer NOT NULL,
        "Severity" integer NOT NULL,
        "Title" text NOT NULL,
        "Description" text NOT NULL,
        "EntityType" text,
        "EntityId" uuid,
        "RiskScore" numeric,
        "FraudProbability" numeric,
        "IsAcknowledged" boolean NOT NULL,
        "IsResolved" boolean NOT NULL,
        "AssignedToUserId" uuid,
        "InvestigationCaseId" uuid,
        "MetadataJson" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_forensic_alerts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_forensic_alerts_investigation_cases_InvestigationCaseId" FOREIGN KEY ("InvestigationCaseId") REFERENCES investigation_cases ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "RolePermissions" (
        "Id" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        "PermissionId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_RolePermissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RolePermissions_Permissions_PermissionId" FOREIGN KEY ("PermissionId") REFERENCES "Permissions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_RolePermissions_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE users (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "Email" character varying(256) NOT NULL,
        "UserName" character varying(256) NOT NULL,
        "PasswordHash" text NOT NULL,
        "FirstName" text NOT NULL,
        "LastName" text NOT NULL,
        "PhoneNumber" text,
        "IsActive" boolean NOT NULL,
        "MfaEnabled" boolean NOT NULL,
        "MfaSecret" text,
        "LastLoginAt" timestamp with time zone,
        "RefreshToken" text,
        "RefreshTokenExpiry" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_users" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_users_tenants_TenantId" FOREIGN KEY ("TenantId") REFERENCES tenants ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE payments (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "PaymentNumber" text NOT NULL,
        "InvoiceNumber" text,
        "Amount" numeric(18,2) NOT NULL,
        "Currency" text NOT NULL,
        "PaymentDate" timestamp with time zone NOT NULL,
        "VendorId" uuid,
        "VendorName" text,
        "Department" text,
        "CostCenter" text,
        "Description" text,
        "InitiatedBy" text,
        "ApprovedBy" text,
        "PaymentMethod" text,
        "BankAccount" text,
        "RiskScore" numeric,
        "IsAnomaly" boolean NOT NULL,
        "SourceSystem" text,
        "ExternalId" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_payments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_payments_Vendors_VendorId" FOREIGN KEY ("VendorId") REFERENCES "Vendors" ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "PurchaseOrders" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "OrderNumber" text NOT NULL,
        "VendorId" uuid,
        "Amount" numeric NOT NULL,
        "OrderDate" timestamp with time zone NOT NULL,
        "Department" text,
        "RequestedBy" text,
        "ApprovedBy" text,
        "ApprovalThreshold" numeric,
        "Status" text NOT NULL,
        "ExternalId" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_PurchaseOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseOrders_Vendors_VendorId" FOREIGN KEY ("VendorId") REFERENCES "Vendors" ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "RefreshTokens" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "Token" text NOT NULL,
        "ExpiresAt" timestamp with time zone NOT NULL,
        "RevokedAt" timestamp with time zone,
        "ReplacedByToken" text,
        "CreatedByIp" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_RefreshTokens" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RefreshTokens_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE TABLE "UserRoles" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_UserRoles" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserRoles_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserRoles_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_CaseAttachments_CaseId" ON "CaseAttachments" ("CaseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_CaseNotes_CaseId" ON "CaseNotes" ("CaseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_forensic_alerts_InvestigationCaseId" ON forensic_alerts ("InvestigationCaseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_forensic_alerts_TenantId_Severity_IsResolved" ON forensic_alerts ("TenantId", "Severity", "IsResolved");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_ImportJobs_ErpConnectionId" ON "ImportJobs" ("ErpConnectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_investigation_cases_TenantId_CaseNumber" ON investigation_cases ("TenantId", "CaseNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_payments_TenantId_InvoiceNumber" ON payments ("TenantId", "InvoiceNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_payments_TenantId_PaymentNumber" ON payments ("TenantId", "PaymentNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_payments_VendorId" ON payments ("VendorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_PayrollRecords_EmployeeId" ON "PayrollRecords" ("EmployeeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrders_VendorId" ON "PurchaseOrders" ("VendorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_RefreshTokens_UserId" ON "RefreshTokens" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_RolePermissions_PermissionId" ON "RolePermissions" ("PermissionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_RolePermissions_RoleId" ON "RolePermissions" ("RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_tenants_Code" ON tenants ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_tenants_ParentTenantId" ON tenants ("ParentTenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_UserRoles_RoleId" ON "UserRoles" ("RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE INDEX "IX_UserRoles_UserId" ON "UserRoles" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_users_TenantId_Email" ON users ("TenantId", "Email");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260616190717_InitialCreate') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260616190717_InitialCreate', '8.0.11');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;


DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    ALTER TABLE payments ADD "FlagReason" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    ALTER TABLE payments ADD "FlagSource" integer;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    ALTER TABLE payments ADD "FlaggedAt" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    ALTER TABLE payments ADD "IsFlagged" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE integration_health_snapshots (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ErpConnectionId" uuid NOT NULL,
        "IsConnected" boolean NOT NULL,
        "LastSyncAt" timestamp with time zone,
        "TotalRecordsImported" integer NOT NULL,
        "TotalRecordsFailed" integer NOT NULL,
        "DataQualityScore" numeric NOT NULL,
        "IntegrationHealthScore" numeric NOT NULL,
        "StatusMessage" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_integration_health_snapshots" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_integration_health_snapshots_ErpConnections_ErpConnectionId" FOREIGN KEY ("ErpConnectionId") REFERENCES "ErpConnections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE odbc_connection_profiles (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ErpConnectionId" uuid NOT NULL,
        "ServerName" text NOT NULL,
        "DatabaseName" text NOT NULL,
        "Port" integer NOT NULL,
        "DriverType" integer NOT NULL,
        "Dsn" text,
        "UseDsn" boolean NOT NULL,
        "UseSsl" boolean NOT NULL,
        "ReadOnly" boolean NOT NULL,
        "PoolSize" integer NOT NULL,
        "EncryptedUsername" text NOT NULL,
        "EncryptedPassword" text NOT NULL,
        "AllowedIpRanges" text,
        "LastTestedAt" timestamp with time zone,
        "LastTestStatus" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_odbc_connection_profiles" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_odbc_connection_profiles_ErpConnections_ErpConnectionId" FOREIGN KEY ("ErpConnectionId") REFERENCES "ErpConnections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE pos_cashier_logins (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "CashierId" uuid NOT NULL,
        "CashierName" text NOT NULL,
        "DeviceId" text NOT NULL,
        "Location" text,
        "LoggedInAt" timestamp with time zone NOT NULL,
        "LoggedOutAt" timestamp with time zone,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_pos_cashier_logins" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE pos_store_settings (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "MaxDiscountPercent" numeric(8,2) NOT NULL,
        "BusinessOpenTime" time without time zone NOT NULL,
        "BusinessCloseTime" time without time zone NOT NULL,
        "LargeCashThreshold" numeric(18,2) NOT NULL,
        "HighValueThreshold" numeric(18,2) NOT NULL,
        "UnusualAmountMultiplier" numeric(8,2) NOT NULL,
        "RefundWindowMinutes" integer NOT NULL,
        "MaxRefundsInWindow" integer NOT NULL,
        "VoidWindowHours" integer NOT NULL,
        "MaxVoidsInWindow" integer NOT NULL,
        "PriceOverrideWindowHours" integer NOT NULL,
        "MaxPriceOverridesInWindow" integer NOT NULL,
        "DuplicateWindowMinutes" integer NOT NULL,
        "FailedPaymentThreshold" integer NOT NULL,
        "RapidWindowMinutes" integer NOT NULL,
        "RapidTransactionCount" integer NOT NULL,
        "RapidMaxAvgSeconds" integer NOT NULL,
        "RepeatedCustomerWindowHours" integer NOT NULL,
        "RepeatedCustomerCount" integer NOT NULL,
        "NoSaleDrawerWindowHours" integer NOT NULL,
        "MaxNoSaleDrawerOpens" integer NOT NULL,
        "MaxSimultaneousLoginDevices" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_pos_store_settings" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE pos_transactions (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "TransactionNumber" text NOT NULL,
        "CashierId" uuid NOT NULL,
        "CashierName" text NOT NULL,
        "CustomerId" uuid,
        "CustomerName" text,
        "Kind" integer NOT NULL,
        "Amount" numeric(18,2) NOT NULL,
        "SubTotal" numeric(18,2) NOT NULL,
        "DiscountAmount" numeric(18,2) NOT NULL,
        "DiscountPercent" numeric(8,2) NOT NULL,
        "IsManualDiscount" boolean NOT NULL,
        "ManualPriceOverrideCount" integer NOT NULL,
        "PaymentMethod" integer NOT NULL,
        "CashAmount" numeric(18,2) NOT NULL,
        "PaymentFailureCount" integer NOT NULL,
        "ProcessingDurationSeconds" integer NOT NULL,
        "DeviceId" text,
        "LoginLocation" text,
        "ItemsJson" text NOT NULL,
        "ItemFingerprint" text,
        "ProcessedAt" timestamp with time zone NOT NULL,
        "FraudScore" integer NOT NULL,
        "RiskLevel" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_pos_transactions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE sync_job_runs (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ErpConnectionId" uuid NOT NULL,
        "Status" integer NOT NULL,
        "TriggeredBy" integer NOT NULL,
        "RecordsImported" integer NOT NULL,
        "RecordsFailed" integer NOT NULL,
        "TablesProcessed" integer NOT NULL,
        "DataQualityScore" numeric NOT NULL,
        "IntegrationHealthScore" numeric NOT NULL,
        "StartedAt" timestamp with time zone NOT NULL,
        "CompletedAt" timestamp with time zone,
        "ErrorSummary" text,
        "DetailsJson" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_sync_job_runs" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_sync_job_runs_ErpConnections_ErpConnectionId" FOREIGN KEY ("ErpConnectionId") REFERENCES "ErpConnections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE "SyncScheduleConfigs" (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ErpConnectionId" uuid NOT NULL,
        "Schedule" integer NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "LastRunAt" timestamp with time zone,
        "NextRunAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_SyncScheduleConfigs" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SyncScheduleConfigs_ErpConnections_ErpConnectionId" FOREIGN KEY ("ErpConnectionId") REFERENCES "ErpConnections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE table_mappings (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "ErpConnectionId" uuid NOT NULL,
        "DataModule" integer NOT NULL,
        "SourceSchema" text NOT NULL,
        "SourceTable" text NOT NULL,
        "TargetEntity" text NOT NULL,
        "FieldMappingsJson" text NOT NULL,
        "IncrementalColumn" text,
        "LastWatermark" text,
        "IsEnabled" boolean NOT NULL,
        "CdcEnabled" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_table_mappings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_table_mappings_ErpConnections_ErpConnectionId" FOREIGN KEY ("ErpConnectionId") REFERENCES "ErpConnections" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE transaction_flags (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "PaymentId" uuid NOT NULL,
        "Reason" text NOT NULL,
        "Source" integer NOT NULL,
        "EngineType" integer,
        "FlaggedByUserId" uuid,
        "IsActive" boolean NOT NULL,
        "FlaggedAt" timestamp with time zone NOT NULL,
        "ClearedAt" timestamp with time zone,
        "ClearedByUserId" uuid,
        "AlertId" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_transaction_flags" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_transaction_flags_payments_PaymentId" FOREIGN KEY ("PaymentId") REFERENCES payments ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE TABLE pos_fraud_alerts (
        "Id" uuid NOT NULL,
        "TenantId" uuid NOT NULL,
        "PosTransactionId" uuid NOT NULL,
        "FraudScore" integer NOT NULL,
        "RiskLevel" integer NOT NULL,
        "ReasonsJson" text NOT NULL,
        "Recommendation" text NOT NULL,
        "IsReviewed" boolean NOT NULL,
        "ReviewedByUserId" uuid,
        "ReviewedAt" timestamp with time zone,
        "IsResolved" boolean NOT NULL,
        "ResolvedByUserId" uuid,
        "ResolvedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "UpdatedAt" timestamp with time zone,
        "IsDeleted" boolean NOT NULL,
        CONSTRAINT "PK_pos_fraud_alerts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_pos_fraud_alerts_pos_transactions_PosTransactionId" FOREIGN KEY ("PosTransactionId") REFERENCES pos_transactions ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE UNIQUE INDEX "IX_integration_health_snapshots_ErpConnectionId" ON integration_health_snapshots ("ErpConnectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE UNIQUE INDEX "IX_odbc_connection_profiles_ErpConnectionId" ON odbc_connection_profiles ("ErpConnectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_pos_cashier_logins_TenantId_CashierId_IsActive" ON pos_cashier_logins ("TenantId", "CashierId", "IsActive");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_pos_fraud_alerts_PosTransactionId" ON pos_fraud_alerts ("PosTransactionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_pos_fraud_alerts_TenantId_IsResolved_CreatedAt" ON pos_fraud_alerts ("TenantId", "IsResolved", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE UNIQUE INDEX "IX_pos_store_settings_TenantId" ON pos_store_settings ("TenantId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_pos_transactions_TenantId_CashierId_ProcessedAt" ON pos_transactions ("TenantId", "CashierId", "ProcessedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_pos_transactions_TenantId_CustomerId_ProcessedAt" ON pos_transactions ("TenantId", "CustomerId", "ProcessedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_pos_transactions_TenantId_TransactionNumber" ON pos_transactions ("TenantId", "TransactionNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_sync_job_runs_ErpConnectionId_StartedAt" ON sync_job_runs ("ErpConnectionId", "StartedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_SyncScheduleConfigs_ErpConnectionId" ON "SyncScheduleConfigs" ("ErpConnectionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_table_mappings_ErpConnectionId_DataModule" ON table_mappings ("ErpConnectionId", "DataModule");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_transaction_flags_PaymentId" ON transaction_flags ("PaymentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    CREATE INDEX "IX_transaction_flags_TenantId_PaymentId_IsActive" ON transaction_flags ("TenantId", "PaymentId", "IsActive");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260617001520_SupabaseSchemaSync') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20260617001520_SupabaseSchemaSync', '8.0.11');
    END IF;
END $EF$;
COMMIT;

