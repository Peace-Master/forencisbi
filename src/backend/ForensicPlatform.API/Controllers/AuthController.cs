using ForensicPlatform.Application.DTOs.Auth;
using ForensicPlatform.Application.DTOs.Dashboard;
using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Features.Auth.Commands;
using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new LoginCommand(request.Email, request.Password, request.TenantId), cancellationToken);
        return result.Success ? Ok(result) : Unauthorized(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<AuthResponseDto>>> Refresh([FromBody] RefreshTokenRequestDto request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var result = await mediator.Send(new RefreshTokenCommand(request.RefreshToken, ip), cancellationToken);
        return result.Success ? Ok(result) : Unauthorized(result);
    }
}

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class DashboardController(IMediator mediator, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<DashboardDto>>> Get(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var role = currentUser.Roles.FirstOrDefault() ?? SystemRoles.ReadOnlyUser;
        var result = await mediator.Send(new GetDashboardQuery(currentUser.TenantId.Value, role), cancellationToken);
        return Ok(result);
    }
}
