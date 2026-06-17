using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.DTOs.Auth;
using FluentValidation;
using MediatR;

namespace ForensicPlatform.Application.Features.Auth.Commands;

public record RefreshTokenCommand(string RefreshToken, string IpAddress) : IRequest<ApiResponse<AuthResponseDto>>;

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class RefreshTokenCommandHandler(IAuthService authService)
    : IRequestHandler<RefreshTokenCommand, ApiResponse<AuthResponseDto>>
{
    public async Task<ApiResponse<AuthResponseDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var result = await authService.RefreshTokenAsync(request.RefreshToken, request.IpAddress, cancellationToken);
        return result is null
            ? ApiResponse<AuthResponseDto>.Fail("Invalid or expired refresh token.")
            : ApiResponse<AuthResponseDto>.Ok(result);
    }
}
