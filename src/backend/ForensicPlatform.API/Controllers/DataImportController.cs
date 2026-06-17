using System.IO.Compression;
using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.DataSources;
using ForensicPlatform.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/data")]
[Authorize]
public class DataImportController(
    IThesisDataImporter thesisImporter,
    IDemoDataSeeder demoDataSeeder,
    ISystemDataResetService systemDataResetService,
    ICurrentUserService currentUser,
    IConfiguration configuration) : ControllerBase
{
    private static readonly HashSet<string> ThesisCsvFiles =
    [
        "payments.csv", "vendors.csv", "purchase_orders.csv",
        "budgets.csv", "employees.csv", "user_roles.csv"
    ];

    [HttpGet("templates")]
    public ActionResult<ApiResponse<object>> ListImportTemplates()
    {
        var dir = ResolveTemplateDirectory(configuration);
        var items = ImportTemplateCatalog.Templates.Select(t => new
        {
            t.FileName,
            t.Entity,
            t.Description,
            requiredColumns = t.RequiredColumns,
            downloadUrl = $"/api/v1/data/templates/{t.FileName}",
            exists = System.IO.File.Exists(Path.Combine(dir, t.FileName))
        });
        return Ok(ApiResponse<object>.Ok(new { templateDirectory = dir, zipDownloadUrl = "/api/v1/data/templates/download-zip", items }));
    }

    [HttpGet("templates/download-zip")]
    public ActionResult DownloadTemplateZip()
    {
        var dir = ResolveTemplateDirectory(configuration);
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var template in ImportTemplateCatalog.Templates)
            {
                var path = Path.Combine(dir, template.FileName);
                if (!System.IO.File.Exists(path)) continue;
                var entry = archive.CreateEntry(template.FileName, CompressionLevel.Fastest);
                using var entryStream = entry.Open();
                using var fileStream = System.IO.File.OpenRead(path);
                fileStream.CopyTo(entryStream);
            }
        }
        memory.Position = 0;
        return File(memory.ToArray(), "application/zip", "erp-import-templates.zip");
    }

    [HttpGet("templates/{fileName}")]
    public ActionResult DownloadTemplate(string fileName)
    {
        if (!ImportTemplateCatalog.FileNames.Contains(fileName))
            return BadRequest(ApiResponse<object>.Fail($"Unknown template: {fileName}"));

        var path = Path.Combine(ResolveTemplateDirectory(configuration), fileName);
        if (!System.IO.File.Exists(path))
            return NotFound(ApiResponse<object>.Fail($"Template not found: {fileName}"));

        return PhysicalFile(path, "text/csv", fileName);
    }

    [HttpGet("thesis/csv")]
    public ActionResult<ApiResponse<object>> ListThesisCsvFiles()
    {
        var dataDir = ResolveThesisDataDirectory(configuration);
        if (!Directory.Exists(dataDir))
            return NotFound(ApiResponse<object>.Fail($"Thesis data directory not found: {dataDir}"));

        var files = ThesisCsvFiles
            .Select(name =>
            {
                var path = Path.Combine(dataDir, name);
                return new
                {
                    name,
                    exists = System.IO.File.Exists(path),
                    sizeBytes = System.IO.File.Exists(path) ? new FileInfo(path).Length : 0,
                    downloadUrl = $"/api/v1/data/thesis/csv/{name}"
                };
            })
            .ToList();

        return Ok(ApiResponse<object>.Ok(new
        {
            dataDirectory = dataDir,
            zipDownloadUrl = "/api/v1/data/thesis/csv/download-zip",
            files
        }));
    }

    [HttpGet("thesis/csv/download-zip")]
    public ActionResult DownloadThesisCsvZip()
    {
        var dataDir = ResolveThesisDataDirectory(configuration);
        if (!Directory.Exists(dataDir))
            return NotFound(ApiResponse<object>.Fail($"Thesis data directory not found: {dataDir}"));

        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var name in ThesisCsvFiles)
            {
                var path = Path.Combine(dataDir, name);
                if (!System.IO.File.Exists(path)) continue;
                var entry = archive.CreateEntry(name, CompressionLevel.Fastest);
                using var entryStream = entry.Open();
                using var fileStream = System.IO.File.OpenRead(path);
                fileStream.CopyTo(entryStream);
            }
        }

        memory.Position = 0;
        return File(memory.ToArray(), "application/zip", "thesis-demo-data.zip");
    }

    [HttpGet("thesis/csv/{fileName}")]
    public ActionResult DownloadThesisCsv(string fileName)
    {
        if (!ThesisCsvFiles.Contains(fileName))
            return BadRequest(ApiResponse<object>.Fail($"Unknown CSV file: {fileName}"));

        var dataDir = ResolveThesisDataDirectory(configuration);
        var path = Path.Combine(dataDir, fileName);
        if (!System.IO.File.Exists(path))
            return NotFound(ApiResponse<object>.Fail($"File not found: {fileName}"));

        return PhysicalFile(path, "text/csv", fileName);
    }

    [HttpPost("demo/load")]
    public async Task<ActionResult<ApiResponse<object>>> LoadDemoData(
        [FromQuery] bool force = false,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var result = await demoDataSeeder.LoadDemoDataAsync(currentUser.TenantId.Value, force, cancellationToken);
        if (!result.Loaded)
            return BadRequest(ApiResponse<object>.Fail(result.Message));

        return Ok(ApiResponse<object>.Ok(new
        {
            result.Message,
            payments = result.Import?.Payments,
            vendors = result.Import?.Vendors,
            purchaseOrders = result.Import?.PurchaseOrders,
            budgets = result.Import?.Budgets,
            employees = result.Import?.Employees,
            erpConnectionsCreated = result.ErpConnectionsCreated,
            investigationCasesCreated = result.InvestigationCasesCreated,
            autoAnalytics = result.Import?.Analytics is null ? null : new
            {
                result.Import.Analytics.TotalFindings,
                result.Import.Analytics.EnginesRun,
                engines = result.Import.Analytics.Results.Select(r => new { r.Engine, r.FindingsCount, r.Success })
            }
        }));
    }

    [HttpPost("reset")]
    public async Task<ActionResult<ApiResponse<object>>> ResetOperationalData(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        if (!currentUser.IsInRole(SystemRoles.SuperAdministrator) &&
            !currentUser.IsInRole(SystemRoles.MunicipalityAdministrator))
        {
            return Forbid();
        }

        var result = await systemDataResetService.ResetOperationalDataAsync(
            currentUser.TenantId.Value,
            cancellationToken);

        if (!result.Success)
            return BadRequest(ApiResponse<object>.Fail(result.Message));

        return Ok(ApiResponse<object>.Ok(new
        {
            result.Message,
            deleted = result.DeletedCounts
        }));
    }

    [HttpPost("import/thesis")]
    public async Task<ActionResult<ApiResponse<object>>> ImportThesisData(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var dataDir = ResolveThesisDataDirectory(configuration);
        if (!Directory.Exists(dataDir))
            return BadRequest(ApiResponse<object>.Fail($"Thesis data directory not found: {dataDir}"));

        var result = await thesisImporter.ImportAsync(currentUser.TenantId.Value, dataDir, clearExisting: true, cancellationToken);
        return Ok(ApiResponse<object>.Ok(BuildImportResponse(dataDir, result)));
    }

    [HttpPost("import/thesis/upload")]
    [RequestSizeLimit(50_000_000)]
    public async Task<ActionResult<ApiResponse<object>>> UploadAndImportThesisData(
        [FromForm] List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        if (files.Count == 0)
            return BadRequest(ApiResponse<object>.Fail("Upload at least one CSV file or a thesis-demo-data.zip archive."));

        var tempDir = Path.Combine(Path.GetTempPath(), "forensic-thesis-import", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            foreach (var file in files)
            {
                if (file.Length == 0) continue;

                if (file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    var zipPath = Path.Combine(tempDir, file.FileName);
                    await using (var stream = System.IO.File.Create(zipPath))
                        await file.CopyToAsync(stream, cancellationToken);

                    ZipFile.ExtractToDirectory(zipPath, tempDir);
                    continue;
                }

                if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                    return BadRequest(ApiResponse<object>.Fail($"Unsupported file type: {file.FileName}"));

                var safeName = Path.GetFileName(file.FileName);
                if (!ThesisCsvFiles.Contains(safeName))
                    return BadRequest(ApiResponse<object>.Fail($"Unexpected CSV file: {safeName}. Expected one of: {string.Join(", ", ThesisCsvFiles)}"));

                var dest = Path.Combine(tempDir, safeName);
                await using (var stream = System.IO.File.Create(dest))
                    await file.CopyToAsync(stream, cancellationToken);
            }

            var missing = ThesisCsvFiles.Where(f => f != "user_roles.csv" && !System.IO.File.Exists(Path.Combine(tempDir, f))).ToList();
            if (missing.Count > 0)
                return BadRequest(ApiResponse<object>.Fail($"Missing required CSV files after upload: {string.Join(", ", missing)}"));

            var result = await thesisImporter.ImportAsync(currentUser.TenantId.Value, tempDir, clearExisting: true, cancellationToken);
            return Ok(ApiResponse<object>.Ok(BuildImportResponse(tempDir, result, uploaded: true)));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* best effort cleanup */ }
        }
    }

    private static object BuildImportResponse(string dataDir, ThesisImportResult result, bool uploaded = false) => new
    {
        message = uploaded
            ? "Thesis CSV data uploaded and imported. Forensic analysis ran automatically."
            : "Thesis CSV data imported successfully. Forensic analysis ran automatically.",
        dataDirectory = dataDir,
        result.Payments,
        result.Vendors,
        result.PurchaseOrders,
        result.Budgets,
        result.Employees,
        autoAnalytics = result.Analytics is null ? null : new
        {
            result.Analytics.TotalFindings,
            result.Analytics.EnginesRun,
            engines = result.Analytics.Results.Select(r => new { r.Engine, r.FindingsCount, r.Success, r.Error })
        },
        csvDownloads = new
        {
            listUrl = "/api/v1/data/thesis/csv",
            zipUrl = "/api/v1/data/thesis/csv/download-zip"
        },
        expectedFindings = new
        {
            benford = "Significant digit deviation in procurement payments (order-splitting near thresholds)",
            duplicatePayments = "~31 duplicate/near-duplicate instances",
            orderSplitting = "Multiple sub-threshold orders from Norton/Ruwa vendors",
            vendorRisk = "3 vendors ~38% spend concentration; 7 suspended vendors with active payments",
            segregationOfDuties = "58 payments with same initiator and approver",
            payrollFraud = "Duplicate bank account and inactive employee with salary",
            budgetMonitoring = "Procurement and Payroll department overruns"
        }
    };

    private static string ResolveThesisDataDirectory(IConfiguration configuration)
    {
        var configured = configuration["ThesisData:Directory"];
        if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
            return Path.GetFullPath(configured);

        var candidates = new[]
        {
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "data", "thesis")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "data", "thesis")),
            @"C:\Users\Admin\Documents\forencic\data\thesis"
        };

        return candidates.FirstOrDefault(Directory.Exists) ?? candidates[^1];
    }

    private static string ResolveTemplateDirectory(IConfiguration configuration)
    {
        var configured = configuration["ImportTemplates:Directory"];
        if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
            return Path.GetFullPath(configured);

        var candidates = new[]
        {
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "data", "templates")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "data", "templates")),
            @"C:\Users\Admin\Documents\forencic\data\templates"
        };

        return candidates.FirstOrDefault(Directory.Exists) ?? candidates[^1];
    }
}
