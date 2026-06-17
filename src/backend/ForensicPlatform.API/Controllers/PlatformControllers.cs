using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Features.Analytics.Commands;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.DataSources;
using ForensicPlatform.Infrastructure.ErpConnectors;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Services;
using ForensicPlatform.Infrastructure.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class AnalyticsController(
    IMediator mediator,
    ICurrentUserService currentUser,
    IAnalyticsReportService analyticsReports) : ControllerBase
{
    [HttpPost("run/{engineType}")]
    public async Task<ActionResult<ApiResponse<AnalyticsResultDto>>> RunEngine(
        AnalyticsEngineType engineType, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var result = await mediator.Send(new RunAnalyticsCommand(currentUser.TenantId.Value, engineType), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("run-all")]
    public async Task<ActionResult<ApiResponse<AnalyticsResultDto>>> RunAllEngines(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var result = await mediator.Send(new RunAllAnalyticsCommand(currentUser.TenantId.Value), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("reports/{reportId:guid}/download")]
    public async Task<IActionResult> DownloadReport(Guid reportId, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var stored = await analyticsReports.GetStoredReportAsync(currentUser.TenantId.Value, reportId, cancellationToken);
        if (stored is null) return NotFound(ApiResponse<object>.Fail("Report not found or expired."));
        return File(stored.Value.Content, stored.Value.ContentType, stored.Value.FileName);
    }

    [HttpGet("engines")]
    public ActionResult<ApiResponse<IEnumerable<string>>> GetEngines()
    {
        var engines = Enum.GetNames<AnalyticsEngineType>();
        return Ok(ApiResponse<IEnumerable<string>>.Ok(engines));
    }
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class AlertsController(ApplicationDbContext db, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAlerts([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var query = db.Alerts.Where(a => a.TenantId == currentUser.TenantId && !a.IsDeleted);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new { a.Id, a.Title, a.Description, Severity = a.Severity.ToString(), Engine = a.EngineType.ToString(), a.RiskScore, a.IsResolved, a.CreatedAt })
            .ToListAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { items, page, pageSize, total }));
    }
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class InvestigationsController(ApplicationDbContext db, ICurrentUserService currentUser, IAuditLogService auditLog) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetCases(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var tenantId = currentUser.TenantId.Value;
        var cases = await db.Cases
            .Where(c => c.TenantId == tenantId && !c.IsDeleted)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        if (cases.Count == 0)
            return Ok(ApiResponse<object>.Ok(Array.Empty<object>()));

        var caseIds = cases.Select(c => c.Id).ToList();
        var alerts = await db.Alerts
            .Where(a => a.InvestigationCaseId != null && caseIds.Contains(a.InvestigationCaseId.Value) && !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
        var notes = await db.CaseNotes
            .Where(n => caseIds.Contains(n.CaseId) && !n.IsDeleted)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);

        var result = cases.Select(c => MapCaseSummary(c, alerts, notes)).ToList();
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCase(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var investigation = await db.Cases
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId && !c.IsDeleted, cancellationToken);
        if (investigation is null) return NotFound(ApiResponse<object>.Fail("Investigation case not found."));

        var alerts = await db.Alerts
            .Where(a => a.InvestigationCaseId == id && !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
        var notes = await db.CaseNotes
            .Where(n => n.CaseId == id && !n.IsDeleted)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(MapCaseDetail(investigation, alerts, notes)));
    }

    [HttpPost]
    public async Task<IActionResult> CreateCase([FromBody] CreateCaseRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var caseNumber = $"CASE-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var investigation = new Domain.Entities.InvestigationCase
        {
            TenantId = currentUser.TenantId.Value,
            CaseNumber = caseNumber,
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            CreatedByUserId = currentUser.UserId
        };
        db.Cases.Add(investigation);
        await db.SaveChangesAsync(cancellationToken);
        await auditLog.LogAsync(
            currentUser.TenantId.Value,
            currentUser.UserId,
            "InvestigationCreated",
            "InvestigationCase",
            investigation.Id,
            newValues: System.Text.Json.JsonSerializer.Serialize(new { investigation.CaseNumber, investigation.Title }),
            cancellationToken: cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { investigation.Id, investigation.CaseNumber, investigation.Title }));
    }

    [HttpPost("{id:guid}/notes")]
    public async Task<IActionResult> AddNote(Guid id, [FromBody] AddCaseNoteRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null || currentUser.UserId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(ApiResponse<object>.Fail("Comment content is required."));

        var investigation = await db.Cases
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId && !c.IsDeleted, cancellationToken);
        if (investigation is null) return NotFound(ApiResponse<object>.Fail("Investigation case not found."));

        var note = new Domain.Entities.CaseNote
        {
            TenantId = currentUser.TenantId.Value,
            CaseId = id,
            AuthorUserId = currentUser.UserId.Value,
            Content = request.Content.Trim()
        };
        db.CaseNotes.Add(note);
        await db.SaveChangesAsync(cancellationToken);
        await auditLog.LogAsync(
            currentUser.TenantId.Value,
            currentUser.UserId,
            "InvestigationCommentAdded",
            "InvestigationCase",
            id,
            newValues: System.Text.Json.JsonSerializer.Serialize(new { note.Content }),
            cancellationToken: cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { note.Id, note.Content, note.CreatedAt, note.AuthorUserId }));
    }

    private static object MapCaseSummary(
        Domain.Entities.InvestigationCase investigation,
        IReadOnlyList<Domain.Entities.ForensicAlert> alerts,
        IReadOnlyList<Domain.Entities.CaseNote> notes)
    {
        var caseAlerts = alerts.Where(a => a.InvestigationCaseId == investigation.Id).ToList();
        var caseNotes = notes.Where(n => n.CaseId == investigation.Id).ToList();

        return new
        {
            investigation.Id,
            investigation.CaseNumber,
            investigation.Title,
            investigation.Description,
            Status = investigation.Status.ToString(),
            Priority = investigation.Priority.ToString(),
            investigation.Findings,
            investigation.Recommendations,
            investigation.CreatedAt,
            flaggedReportCount = caseAlerts.Count,
            commentCount = caseNotes.Count,
            flaggedReports = caseAlerts.Take(5).Select(MapFlaggedReport),
            comments = caseNotes.Take(5).Select(MapComment),
            relatedReports = DeriveRelatedReports(caseAlerts)
        };
    }

    private static object MapCaseDetail(
        Domain.Entities.InvestigationCase investigation,
        IReadOnlyList<Domain.Entities.ForensicAlert> alerts,
        IReadOnlyList<Domain.Entities.CaseNote> notes) =>
        new
        {
            investigation.Id,
            investigation.CaseNumber,
            investigation.Title,
            investigation.Description,
            Status = investigation.Status.ToString(),
            Priority = investigation.Priority.ToString(),
            investigation.Findings,
            investigation.Recommendations,
            investigation.CreatedAt,
            investigation.ClosedAt,
            flaggedReports = alerts.Select(MapFlaggedReport),
            comments = notes.Select(MapComment),
            relatedReports = DeriveRelatedReports(alerts)
        };

    private static object MapFlaggedReport(Domain.Entities.ForensicAlert alert) => new
    {
        alert.Id,
        Engine = alert.EngineType.ToString(),
        Severity = alert.Severity.ToString(),
        alert.Title,
        alert.Description,
        alert.RiskScore,
        alert.FraudProbability,
        alert.EntityType,
        alert.IsResolved,
        alert.CreatedAt,
        ReportType = InvestigationReportMapper.MapEngineToReportType(alert.EngineType).ToString()
    };

    private static object MapComment(Domain.Entities.CaseNote note) => new
    {
        note.Id,
        note.Content,
        note.AuthorUserId,
        note.CreatedAt
    };

    private static IReadOnlyList<object> DeriveRelatedReports(IEnumerable<Domain.Entities.ForensicAlert> alerts)
    {
        return alerts
            .Select(a => InvestigationReportMapper.MapEngineToReportType(a.EngineType))
            .Distinct()
            .Select(rt => new
            {
                reportType = rt.ToString(),
                name = InvestigationReportMapper.GetReportName(rt),
                description = InvestigationReportMapper.GetReportDescription(rt)
            })
            .Cast<object>()
            .ToList();
    }
}

public record AddCaseNoteRequest(string Content);

internal static class InvestigationReportMapper
{
    public static ReportType MapEngineToReportType(AnalyticsEngineType engine) => engine switch
    {
        AnalyticsEngineType.PayrollFraud => ReportType.PayrollFraudReport,
        AnalyticsEngineType.SegregationOfDuties => ReportType.SodComplianceReport,
        AnalyticsEngineType.VendorRisk => ReportType.VendorRiskReport,
        AnalyticsEngineType.OrderSplitting => ReportType.ProcurementComplianceReport,
        AnalyticsEngineType.BudgetMonitoring => ReportType.BudgetReport,
        AnalyticsEngineType.DuplicatePayment or AnalyticsEngineType.BenfordsLaw or AnalyticsEngineType.AiRiskScoring => ReportType.FraudReport,
        _ => ReportType.AuditReport
    };

    public static string GetReportName(ReportType reportType) => reportType switch
    {
        ReportType.PayrollFraudReport => "Payroll Fraud Report",
        ReportType.SodComplianceReport => "SoD Compliance Report",
        ReportType.VendorRiskReport => "Vendor Risk Report",
        ReportType.ProcurementComplianceReport => "Procurement Compliance Report",
        ReportType.BudgetReport => "Budget Report",
        ReportType.FraudReport => "Fraud Report",
        ReportType.AuditReport => "Audit Report",
        ReportType.ExecutiveDashboard => "Executive Dashboard",
        _ => reportType.ToString()
    };

    public static string GetReportDescription(ReportType reportType) => reportType switch
    {
        ReportType.PayrollFraudReport => "Payroll anomaly and ghost worker indicators linked to this case.",
        ReportType.SodComplianceReport => "Segregation of duties violations supporting this investigation.",
        ReportType.VendorRiskReport => "Supplier concentration and suspended vendor payments.",
        ReportType.ProcurementComplianceReport => "Order-splitting and procurement compliance findings.",
        ReportType.BudgetReport => "Budget overrun and allocation monitoring.",
        ReportType.FraudReport => "Forensic fraud alerts and anomaly summary.",
        ReportType.AuditReport => "Audit trail and compliance activity.",
        ReportType.ExecutiveDashboard => "Executive KPI summary.",
        _ => "Compliance report derived from flagged findings."
    };
}

public record CreateCaseRequest(string Title, string Description, AlertSeverity Priority = AlertSeverity.Medium);

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ErpConnectionsController(
    ApplicationDbContext db,
    IErpImportService importService,
    ICurrentUserService currentUser,
    IConfiguration configuration,
    IDatabaseModeService databaseMode) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetConnections(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var canManageErp = ErpConnectionAccess.CanManageErp(currentUser);
        var connections = await db.ErpConnections
            .Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(connections.Select(c => MapConnection(c, canManageErp))));
    }

    [HttpGet("shared-folder")]
    public async Task<IActionResult> GetSharedFolder(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var connection = await db.ErpConnections
            .Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted && c.IsActive)
            .ToListAsync(cancellationToken);

        var shared = connection.FirstOrDefault(ErpConnectionAccess.IsSharedDataFolder);
        if (shared is null)
            return Ok(ApiResponse<object>.Ok(new { configured = false }));

        var config = ErpConnectionAccess.DeserializeFileConfig(shared.ConnectionConfigJson);
        return Ok(ApiResponse<object>.Ok(new
        {
            configured = true,
            connection = MapConnection(shared, ErpConnectionAccess.CanManageErp(currentUser)),
            folderPath = config?.FolderPath,
            instructions = ErpConnectionAccess.CanManageErp(currentUser)
                ? "Drop CSV exports into this folder, then run Sync to import data for all users."
                : "An administrator manages this folder. Imported data is available to you in Dashboard, Transactions, and Analytics after sync."
        }));
    }

    [HttpGet("connectors")]
    public ActionResult<ApiResponse<object>> GetSupportedConnectors()
    {
        var connectors = new[]
        {
            ConnectorInfo(ErpConnectorType.SageEvolution, "Sage Evolution", "Direct database connector for Sage Evolution.", IntegrationMethod.DirectDatabase),
            ConnectorInfo(ErpConnectorType.Sage300, "Sage 300", "Direct database connector for Sage 300.", IntegrationMethod.DirectDatabase),
            ConnectorInfo(ErpConnectorType.SAP, "SAP", "REST API connector for SAP ERP.", IntegrationMethod.RestApi),
            ConnectorInfo(ErpConnectorType.OracleErp, "Oracle ERP", "REST API connector for Oracle ERP Cloud.", IntegrationMethod.RestApi),
            ConnectorInfo(ErpConnectorType.MicrosoftDynamics, "Microsoft Dynamics", "REST API connector for Dynamics 365 Finance.", IntegrationMethod.RestApi),
            ConnectorInfo(ErpConnectorType.Pastel, "Pastel", "Direct database connector for Pastel Accounting.", IntegrationMethod.DirectDatabase),
            ConnectorInfo(ErpConnectorType.QuickBooks, "QuickBooks", "REST API connector for QuickBooks Online.", IntegrationMethod.RestApi),
            ConnectorInfo(ErpConnectorType.Custom, "Custom ERP", "Import expenditure data from CSV files.", IntegrationMethod.FileImport),
            ConnectorInfo(ErpConnectorType.Custom, "Shared Data Folder", "Administrators drop CSV files; all users view imported data.", IntegrationMethod.FileImport, isSharedDataFolder: true),
        };

        return Ok(ApiResponse<object>.Ok(connectors));
    }

    [HttpPost]
    public async Task<IActionResult> CreateConnection([FromBody] CreateErpConnectionRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(ApiResponse<object>.Fail("Connection name is required."));
        if (request.ConnectorType == ErpConnectorType.Promun)
            return BadRequest(ApiResponse<object>.Fail("Use the Promun wizard to configure Promun ERP connections."));

        if (request.IsSharedDataFolder == true && !ErpConnectionAccess.CanManageErp(currentUser))
            return Forbid();

        var method = request.IntegrationMethod ?? ResolveDefaultMethod(request.ConnectorType);
        if (request.IsSharedDataFolder == true)
            method = IntegrationMethod.FileImport;

        if (request.IsSharedDataFolder == true)
        {
            var existingShared = (await db.ErpConnections
                .Where(c => c.TenantId == currentUser.TenantId && !c.IsDeleted && c.IsActive)
                .ToListAsync(cancellationToken))
                .Any(ErpConnectionAccess.IsSharedDataFolder);

            if (existingShared)
                return BadRequest(ApiResponse<object>.Fail("A shared data folder is already configured. Edit or remove it first."));
        }

        var folderPath = request.FolderPath?.Trim();
        if (request.IsSharedDataFolder == true)
        {
            folderPath ??= ResolveDefaultSharedFolderPath();
            if (string.IsNullOrWhiteSpace(folderPath))
                return BadRequest(ApiResponse<object>.Fail("Folder path is required for a shared data folder."));

            Directory.CreateDirectory(folderPath);
            request = request with { FolderPath = folderPath, WatchFolder = true, FilePattern = "*.csv", FileFormat = "CSV" };
        }

        var schedule = method == IntegrationMethod.FileImport && request.Schedule is ImportSchedule.RealTime or ImportSchedule.Every5Minutes
            ? ImportSchedule.Hourly
            : request.Schedule;
        var configJson = BuildConnectionConfig(method, request);
        if (configJson is null)
            return BadRequest(ApiResponse<object>.Fail("Missing required connection settings for the selected integration method."));

        var connection = new Domain.Entities.ErpConnection
        {
            TenantId = currentUser.TenantId.Value,
            Name = request.Name.Trim(),
            ConnectorType = request.ConnectorType,
            IntegrationMethod = method,
            Schedule = schedule,
            ConnectionConfigJson = configJson,
            IsActive = true,
            LastSyncStatus = request.IsSharedDataFolder == true
                ? "Shared folder configured — drop CSV files and sync"
                : "Configured"
        };

        db.ErpConnections.Add(connection);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new
        {
            connection.Id,
            connection.Name,
            ConnectorType = connection.ConnectorType.ToString(),
            Method = connection.IntegrationMethod.ToString(),
            connection.Schedule,
            connection.IsActive
        }));
    }

    [HttpPost("{id:guid}/sync")]
    public async Task<IActionResult> Sync(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var connection = await db.ErpConnections
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId && !c.IsDeleted, cancellationToken);
        if (connection is null)
            return NotFound(ApiResponse<object>.Fail("Connection not found."));
        if (!ErpConnectionAccess.CanManageConnection(currentUser, connection))
            return Forbid();

        var job = await importService.RunImportAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { job.Id, job.Status, job.RecordsProcessed, job.RecordsFailed }));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var connection = await db.ErpConnections
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == currentUser.TenantId && !c.IsDeleted, cancellationToken);
        if (connection is null)
            return NotFound(ApiResponse<object>.Fail("Connection not found."));
        if (!ErpConnectionAccess.CanManageConnection(currentUser, connection))
            return Forbid();

        connection.IsDeleted = true;
        connection.IsActive = false;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { connection.Id, deleted = true }));
    }

    private static object ConnectorInfo(
        ErpConnectorType type,
        string name,
        string description,
        IntegrationMethod method,
        bool isSharedDataFolder = false) => new
    {
        connectorType = type.ToString(),
        name,
        description,
        defaultMethod = method.ToString(),
        isPromun = type == ErpConnectorType.Promun,
        isLive = LiveConnectionHelper.IsLiveIntegration(method),
        supportsRealTimeNotifications = LiveConnectionHelper.IsLiveIntegration(method),
        isSharedDataFolder
    };

    private static IntegrationMethod ResolveDefaultMethod(ErpConnectorType type) => type switch
    {
        ErpConnectorType.SageEvolution or ErpConnectorType.Sage300 or ErpConnectorType.Pastel => IntegrationMethod.DirectDatabase,
        ErpConnectorType.Custom => IntegrationMethod.FileImport,
        _ => IntegrationMethod.RestApi
    };

    private static string? BuildConnectionConfig(IntegrationMethod method, CreateErpConnectionRequest request) => method switch
    {
        IntegrationMethod.DirectDatabase when !string.IsNullOrWhiteSpace(request.Server) && !string.IsNullOrWhiteSpace(request.Database) =>
            System.Text.Json.JsonSerializer.Serialize(new DatabaseConnectionConfig(
                request.Server!.Trim(),
                request.Database!.Trim(),
                request.Username?.Trim() ?? string.Empty,
                request.Password ?? string.Empty,
                request.DatabaseProvider ?? "SqlServer")),

        IntegrationMethod.RestApi when !string.IsNullOrWhiteSpace(request.ApiBaseUrl) =>
            System.Text.Json.JsonSerializer.Serialize(new RestApiConnectionConfig(
                request.ApiBaseUrl!.Trim(),
                request.ApiKey,
                request.Username,
                request.Password)),

        IntegrationMethod.FileImport when !string.IsNullOrWhiteSpace(request.FolderPath) || !string.IsNullOrWhiteSpace(request.FilePath) =>
            System.Text.Json.JsonSerializer.Serialize(new FileImportConfig(
                request.FilePath?.Trim(),
                request.FolderPath?.Trim(),
                request.FilePattern ?? "*.csv",
                request.FileFormat ?? "CSV",
                request.WatchFolder ?? true,
                request.IsSharedDataFolder ?? false)),

        _ => null
    };

    private string ResolveDefaultSharedFolderPath()
    {
        var configured = configuration["SharedDataFolder:DefaultPath"];
        if (!string.IsNullOrWhiteSpace(configured))
            return Path.GetFullPath(configured);

        return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "data", "imports"));
    }

    private static object MapConnection(Domain.Entities.ErpConnection connection, bool canManageErp)
    {
        var config = ErpConnectionAccess.DeserializeFileConfig(connection.ConnectionConfigJson);
        var isShared = ErpConnectionAccess.IsSharedDataFolder(connection);
        var canManage = canManageErp || !isShared;

        return new
        {
            connection.Id,
            connection.Name,
            ConnectorType = connection.ConnectorType.ToString(),
            Method = connection.IntegrationMethod.ToString(),
            connection.IsActive,
            connection.LastSyncAt,
            connection.LastSyncStatus,
            connection.Schedule,
            isSharedDataFolder = isShared,
            folderPath = config?.FolderPath,
            canManage,
            accessMode = isShared ? (canManage ? "Admin — add & sync data" : "View only") : (canManage ? "Manage" : "View only")
        };
    }

    [HttpGet("live-status")]
    public async Task<IActionResult> GetLiveStatus(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var tenantId = currentUser.TenantId.Value;
        var connectionEntities = await db.ErpConnections
            .Where(c => c.TenantId == tenantId && !c.IsDeleted)
            .ToListAsync(cancellationToken);

        var connectionItems = new List<object>();
        var verifiedCount = 0;
        var configuredCount = 0;

        foreach (var connection in connectionEntities)
        {
            var isVerified = await LiveConnectionHelper.IsVerifiedLiveConnectionAsync(db, connection, cancellationToken);
            var isLiveCapable = LiveConnectionHelper.IsLiveCapable(connection);
            var liveState = LiveConnectionHelper.GetLiveState(connection);

            if (isVerified) verifiedCount++;
            else if (isLiveCapable && liveState == "Configured") configuredCount++;

            connectionItems.Add(new
            {
                connection.Id,
                connection.Name,
                Method = connection.IntegrationMethod.ToString(),
                connection.Schedule,
                connection.LastSyncAt,
                connection.LastSyncStatus,
                connection.IsActive,
                isLiveCapable,
                isVerifiedLive = isVerified,
                liveState
            });
        }

        return Ok(ApiResponse<object>.Ok(new
        {
            hasLiveConnections = verifiedCount > 0,
            hasConfiguredLiveConnections = configuredCount > 0,
            realTimeNotificationsEnabled = verifiedCount > 0,
            verifiedLiveConnectionCount = verifiedCount,
            configuredLiveConnectionCount = configuredCount,
            databaseMode = databaseMode.ActiveMode.ToString(),
            isCloudConnected = databaseMode.IsOnline,
            isRemoteConfigured = databaseMode.IsRemoteConfigured,
            activeStore = databaseMode.IsOnline ? "Supabase" : "SQLite",
            databaseLastCheckedAt = databaseMode.LastCheckedAt,
            databaseLastSyncedAt = databaseMode.LastSyncedAt,
            databaseConnectionError = databaseMode.LastError,
            dataSourceModes = new[]
            {
                new { mode = "ErpIntegration", description = "Connect to ERP via API or ODBC (Promun wizard). Verified after successful sync.", isLive = true },
                new { mode = "DatabaseConnection", description = "Direct SQL connection. Shows as live only after a successful sync or connection test.", isLive = true },
                new { mode = "FolderImport", description = "Shared folder or CSV drop — admins add files; all users view imported data", isLive = false }
            },
            connections = connectionItems
        }));
    }
}

public record CreateErpConnectionRequest(
    string Name,
    ErpConnectorType ConnectorType,
    ImportSchedule Schedule = ImportSchedule.Manual,
    IntegrationMethod? IntegrationMethod = null,
    string? Server = null,
    string? Database = null,
    string? Username = null,
    string? Password = null,
    string? DatabaseProvider = null,
    string? ApiBaseUrl = null,
    string? ApiKey = null,
    string? FilePath = null,
    string? FolderPath = null,
    string? FilePattern = null,
    string? FileFormat = null,
    bool? WatchFolder = null,
    bool? IsSharedDataFolder = null);

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class PaymentsController(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    ITransactionFlagService transactionFlags) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPayments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] bool? flaggedOnly = null,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var query = db.Payments.Where(p => p.TenantId == currentUser.TenantId && !p.IsDeleted);
        if (flaggedOnly == true)
            query = query.Where(p => p.IsFlagged);

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(p => p.PaymentDate)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.PaymentNumber,
                p.InvoiceNumber,
                p.Amount,
                p.PaymentDate,
                p.VendorName,
                p.RiskScore,
                p.IsAnomaly,
                p.IsFlagged,
                p.FlagReason,
                p.FlaggedAt,
                FlagSource = p.FlagSource == null ? null : p.FlagSource.ToString(),
                p.InitiatedBy,
                p.ApprovedBy,
                p.SourceSystem
            })
            .ToListAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { items, page, pageSize, total }));
    }

    [HttpPost("{id:guid}/flag")]
    public async Task<IActionResult> FlagPayment(Guid id, [FromBody] FlagPaymentRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var result = await transactionFlags.FlagPaymentAsync(
            currentUser.TenantId.Value,
            id,
            request.Reason ?? "Manually flagged for investigation.",
            TransactionFlagSource.Manual,
            currentUser.UserId,
            cancellationToken: cancellationToken);

        return result.Success
            ? Ok(ApiResponse<object>.Ok(new { result.FlagId, result.Message }))
            : BadRequest(ApiResponse<object>.Fail(result.Message));
    }

    [HttpPost("{id:guid}/unflag")]
    public async Task<IActionResult> UnflagPayment(Guid id, [FromBody] UnflagPaymentRequest? request, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var ok = await transactionFlags.UnflagPaymentAsync(
            currentUser.TenantId.Value,
            id,
            currentUser.UserId,
            request?.Reason,
            cancellationToken);

        return ok
            ? Ok(ApiResponse<object>.Ok(new { message = "Flag cleared." }))
            : NotFound(ApiResponse<object>.Fail("Payment not found."));
    }
}

public record FlagPaymentRequest(string? Reason);
public record UnflagPaymentRequest(string? Reason);

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "SuperAdministrator,MinistryAdministrator,MunicipalityAdministrator")]
public class TenantsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetTenants(CancellationToken cancellationToken)
    {
        var tenants = await db.Tenants.Where(t => !t.IsDeleted)
            .Select(t => new { t.Id, t.Name, t.Code, t.IsActive, t.PrimaryColor })
            .ToListAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(tenants));
    }
}
