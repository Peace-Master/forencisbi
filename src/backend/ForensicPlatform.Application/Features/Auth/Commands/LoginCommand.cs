using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.DTOs.Auth;
using ForensicPlatform.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace ForensicPlatform.Application.Features.Auth.Commands;

public record LoginCommand(string Email, string Password, Guid? TenantId) : IRequest<ApiResponse<AuthResponseDto>>;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}

public class LoginCommandHandler(IAuthService authService) : IRequestHandler<LoginCommand, ApiResponse<AuthResponseDto>>
{
    public async Task<ApiResponse<AuthResponseDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request.Email, request.Password, request.TenantId, cancellationToken);
        return result is null
            ? ApiResponse<AuthResponseDto>.Fail("Invalid email or password.")
            : ApiResponse<AuthResponseDto>.Ok(result);
    }
}

public interface IAuthService
{
    Task<AuthResponseDto?> LoginAsync(string email, string password, Guid? tenantId, CancellationToken cancellationToken = default);
    Task<AuthResponseDto?> RefreshTokenAsync(string refreshToken, string ipAddress, CancellationToken cancellationToken = default);
    Task<bool> RevokeTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
}
