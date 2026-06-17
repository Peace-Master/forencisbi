using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ForensicPlatform.Application.DTOs.Auth;
using ForensicPlatform.Application.Features.Auth.Commands;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ForensicPlatform.Infrastructure.Identity;

public class JwtTokenService(ApplicationDbContext db, IConfiguration configuration) : Domain.Interfaces.IJwtTokenService
{
    public string GenerateAccessToken(ApplicationUser user, IEnumerable<string> roles)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Secret"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("tenant_id", user.TenantId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(int.Parse(configuration["Jwt:AccessTokenExpirationMinutes"] ?? "60")),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public RefreshToken GenerateRefreshToken(Guid userId, string ipAddress)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        return new RefreshToken
        {
            UserId = userId,
            Token = Convert.ToBase64String(randomBytes),
            ExpiresAt = DateTime.UtcNow.AddDays(int.Parse(configuration["Jwt:RefreshTokenExpirationDays"] ?? "7")),
            CreatedByIp = ipAddress
        };
    }

    public async Task<ApplicationUser?> ValidateRefreshTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var refreshToken = await db.RefreshTokens
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Token == token, cancellationToken);

        if (refreshToken is null || !refreshToken.IsActive) return null;
        return refreshToken.User;
    }
}

public class AuthService(ApplicationDbContext db, Domain.Interfaces.IJwtTokenService jwtTokenService) : IAuthService
{
    public async Task<AuthResponseDto?> LoginAsync(string email, string password, Guid? tenantId, CancellationToken cancellationToken = default)
    {
        var query = db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Where(u => u.Email == email && u.IsActive);

        if (tenantId.HasValue)
            query = query.Where(u => u.TenantId == tenantId.Value);

        var user = await query.FirstOrDefaultAsync(cancellationToken);
        if (user is null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return null;

        user.LastLoginAt = DateTime.UtcNow;
        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var accessToken = jwtTokenService.GenerateAccessToken(user, roles);
        var refreshToken = jwtTokenService.GenerateRefreshToken(user.Id, "0.0.0.0");
        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto(
            accessToken,
            refreshToken.Token,
            refreshToken.ExpiresAt,
            new UserDto(user.Id, user.TenantId, user.Email, user.UserName, user.FirstName, user.LastName, roles));
    }

    public async Task<AuthResponseDto?> RefreshTokenAsync(string refreshToken, string ipAddress, CancellationToken cancellationToken = default)
    {
        var storedToken = await db.RefreshTokens
            .Include(r => r.User).ThenInclude(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(r => r.Token == refreshToken, cancellationToken);

        if (storedToken is null || !storedToken.IsActive) return null;

        storedToken.RevokedAt = DateTime.UtcNow;
        var user = storedToken.User;
        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var newRefresh = jwtTokenService.GenerateRefreshToken(user.Id, ipAddress);
        storedToken.ReplacedByToken = newRefresh.Token;
        db.RefreshTokens.Add(newRefresh);
        await db.SaveChangesAsync(cancellationToken);

        var accessToken = jwtTokenService.GenerateAccessToken(user, roles);
        return new AuthResponseDto(accessToken, newRefresh.Token, newRefresh.ExpiresAt,
            new UserDto(user.Id, user.TenantId, user.Email, user.UserName, user.FirstName, user.LastName, roles));
    }

    public async Task<bool> RevokeTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var storedToken = await db.RefreshTokens.FirstOrDefaultAsync(r => r.Token == refreshToken, cancellationToken);
        if (storedToken is null) return false;
        storedToken.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
