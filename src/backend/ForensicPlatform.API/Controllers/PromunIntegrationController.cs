using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/promun")]
[Authorize]
public class PromunIntegrationController(IPromunIntegrationService promunService, ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost("connections")]
    public async Task<ActionResult<ApiResponse<object>>> CreateConnection([FromBody] CreatePromunConnectionRequest request, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var connection = await promunService.CreatePromunConnectionAsync(
            currentUser.TenantId.Value, request.Name, request.Odbc, request.Schedule, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { connection.Id, connection.Name, connection.ConnectorType, connection.Schedule }));
    }

    [HttpPost("connections/{id:guid}/test")]
    public async Task<ActionResult<ApiResponse<OdbcTestResult>>> TestConnection(Guid id, CancellationToken cancellationToken)
    {
        var result = await promunService.TestConnectionAsync(id, cancellationToken);
        return Ok(ApiResponse<OdbcTestResult>.Ok(result));
    }

    [HttpPost("test")]
    public async Task<ActionResult<ApiResponse<OdbcTestResult>>> TestConnectionConfig([FromBody] OdbcConnectionDto config, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var result = await promunService.TestConnectionAsync(currentUser.TenantId.Value, config, cancellationToken);
        return Ok(ApiResponse<OdbcTestResult>.Ok(result));
    }

    [HttpGet("connections/{id:guid}/discover")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SchemaTableDto>>>> DiscoverSchema(Guid id, CancellationToken cancellationToken)
    {
        var tables = await promunService.DiscoverSchemaAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SchemaTableDto>>.Ok(tables));
    }

    [HttpGet("connections/{id:guid}/tables/{schema}/{table}/columns")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SchemaColumnDto>>>> GetColumns(
        Guid id, string schema, string table, CancellationToken cancellationToken)
    {
        var columns = await promunService.GetTableColumnsAsync(id, schema, table, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SchemaColumnDto>>.Ok(columns));
    }

    [HttpGet("connections/{id:guid}/tables/{schema}/{table}/preview")]
    public async Task<ActionResult<ApiResponse<TablePreviewDto>>> PreviewTable(
        Guid id, string schema, string table, [FromQuery] int limit = 50, CancellationToken cancellationToken = default)
    {
        var preview = await promunService.PreviewTableAsync(id, schema, table, limit, cancellationToken);
        return Ok(ApiResponse<TablePreviewDto>.Ok(preview));
    }

    [HttpGet("connections/{id:guid}/mappings")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TableMappingDto>>>> GetMappings(Guid id, CancellationToken cancellationToken)
    {
        var mappings = await promunService.GetTableMappingsAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TableMappingDto>>.Ok(mappings));
    }

    [HttpPost("connections/{id:guid}/mappings")]
    public async Task<ActionResult<ApiResponse<TableMappingDto>>> SaveMapping(
        Guid id, [FromBody] TableMappingDto mapping, CancellationToken cancellationToken)
    {
        var saved = await promunService.SaveTableMappingAsync(id, mapping, cancellationToken);
        return Ok(ApiResponse<TableMappingDto>.Ok(saved));
    }

    [HttpPost("connections/{id:guid}/sync")]
    public async Task<ActionResult<ApiResponse<object>>> RunSync(
        Guid id, [FromQuery] ImportSchedule trigger = ImportSchedule.Manual, CancellationToken cancellationToken = default)
    {
        var job = await promunService.RunSyncAsync(id, trigger, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new
        {
            job.Id,
            Status = job.Status.ToString(),
            job.RecordsImported,
            job.RecordsFailed,
            job.TablesProcessed,
            job.DataQualityScore,
            job.IntegrationHealthScore
        }));
    }

    [HttpGet("connections/{id:guid}/dashboard")]
    public async Task<ActionResult<ApiResponse<SyncDashboardDto>>> GetDashboard(Guid id, CancellationToken cancellationToken)
    {
        var dashboard = await promunService.GetDashboardAsync(id, cancellationToken);
        return Ok(ApiResponse<SyncDashboardDto>.Ok(dashboard));
    }

    [HttpGet("modules")]
    public ActionResult<ApiResponse<object>> GetPromunModules()
    {
        var modules = Enum.GetNames<PromunDataModule>().Select((name, i) => new { id = i + 1, name }).ToList();
        return Ok(ApiResponse<object>.Ok(modules));
    }
}

public record CreatePromunConnectionRequest(string Name, OdbcConnectionDto Odbc, ImportSchedule Schedule = ImportSchedule.Daily);
