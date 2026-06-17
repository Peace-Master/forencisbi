using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.DTOs.Reports;
using ForensicPlatform.Application.Features.Reports.Commands;
using ForensicPlatform.Application.Features.Reports.Queries;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ReportsController(IMediator mediator, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ReportDefinitionDto>>>> ListReports(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ListReportsQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{reportType}/generate")]
    public async Task<IActionResult> GenerateReport(
        ReportType reportType,
        [FromQuery] ReportFormat format = ReportFormat.Pdf,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GenerateReportQuery(reportType, format), cancellationToken);
        return File(result.Content, result.ContentType, result.FileName);
    }

    [HttpPost("{reportType}/generate")]
    public Task<IActionResult> GenerateReportPost(
        ReportType reportType,
        [FromQuery] ReportFormat format = ReportFormat.Pdf,
        CancellationToken cancellationToken = default) =>
        GenerateReport(reportType, format, cancellationToken);

    [HttpPost("{reportType}/share")]
    public async Task<ActionResult<ApiResponse<ShareReportResultDto>>> ShareReport(
        ReportType reportType,
        [FromBody] ShareReportRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!UserAccess.CanManageUsers(currentUser))
            return Forbid();

        var result = await mediator.Send(new ShareReportCommand(reportType, request), cancellationToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
