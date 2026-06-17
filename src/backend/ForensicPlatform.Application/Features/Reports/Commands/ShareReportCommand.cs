using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.DTOs.Reports;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using MediatR;

namespace ForensicPlatform.Application.Features.Reports.Commands;

public record ShareReportCommand(
    ReportType ReportType,
    ShareReportRequestDto Request) : IRequest<ApiResponse<ShareReportResultDto>>;

public class ShareReportCommandHandler(IReportShareService reportShare, ICurrentUserService currentUser)
    : IRequestHandler<ShareReportCommand, ApiResponse<ShareReportResultDto>>
{
    public async Task<ApiResponse<ShareReportResultDto>> Handle(
        ShareReportCommand command,
        CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null || currentUser.UserId is null)
            return ApiResponse<ShareReportResultDto>.Fail("Unauthorized.");

        var (result, error) = await reportShare.ShareAsync(
            currentUser.TenantId.Value,
            currentUser.UserId.Value,
            command.ReportType,
            command.Request.Format,
            command.Request.UserIds,
            command.Request.Message,
            cancellationToken);

        return error is not null
            ? ApiResponse<ShareReportResultDto>.Fail(error)
            : ApiResponse<ShareReportResultDto>.Ok(result!, "Report shared via email.");
    }
}
