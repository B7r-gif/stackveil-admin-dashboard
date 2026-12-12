using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StackVeil.Application.Abstractions;
using StackVeil.Application.DTOs;
using StackVeil.Domain.Entities;

namespace StackVeil.Infrastructure.Identity;

public sealed class AccountService(
    IStackVeilDbContext database,
    IPasswordHasher<User> passwordHasher,
    IOptions<JwtOptions> options,
    ILogger<AccountService> logger) : IAccountService
{
    private readonly JwtOptions _options = options.Value;

    public async Task<AuthSessionDto?> LoginAsync(
        string email,
        string password,
        string? remoteIp,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var user = await LoadUserAsync(normalizedEmail, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        if (user is null || !user.IsActive ||
            (user.LockoutEndAt is DateTimeOffset lockoutEnd && lockoutEnd > now))
        {
            return null;
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            user.FailedAccessCount = (short)Math.Min(short.MaxValue, user.FailedAccessCount + 1);
            if (user.FailedAccessCount >= _options.MaxFailedLoginAttempts)
            {
                user.LockoutEndAt = now.AddMinutes(_options.LockoutMinutes);
                logger.LogWarning("Account {UserId} locked after failed sign-in attempts.", user.Id);
            }

            await database.SaveChangesAsync(cancellationToken);
            return null;
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
        }

        user.FailedAccessCount = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = now;
        var session = CreateSession(user, remoteIp, userAgent, now);
        database.RefreshTokens.Add(session.RefreshTokenEntity);
        AddAuditRecord(user.Id, "auth.login", "user", user.Id, remoteIp, userAgent);
        await database.SaveChangesAsync(cancellationToken);

        return session.Dto;
    }

    public async Task<AuthSessionDto?> RefreshAsync(
        string refreshToken,
        string? remoteIp,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var tokenHash = HashToken(refreshToken);
        var storedToken = await database.RefreshTokens.SingleOrDefaultAsync(
            token => token.TokenHash == tokenHash,
            cancellationToken);
        if (storedToken is null || storedToken.RevokedAt is not null ||
            storedToken.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return null;
        }

        var user = await LoadUserByIdAsync(storedToken.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            storedToken.RevokedAt = DateTimeOffset.UtcNow;
            await database.SaveChangesAsync(cancellationToken);
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        var replacement = CreateSession(user, remoteIp, userAgent, now);
        var changed = await database.RefreshTokens
            .Where(token => token.Id == storedToken.Id &&
                            token.RevokedAt == null &&
                            token.ExpiresAt > now)
            .ExecuteUpdateAsync(
                update => update.SetProperty(token => token.RevokedAt, now),
                cancellationToken);
        if (changed != 1)
        {
            return null;
        }

        storedToken.RevokedAt = now;
        storedToken.ReplacedByTokenId = replacement.RefreshTokenEntity.Id;
        database.RefreshTokens.Add(replacement.RefreshTokenEntity);
        AddAuditRecord(user.Id, "auth.refresh", "user", user.Id, remoteIp, userAgent);
        await database.SaveChangesAsync(cancellationToken);
        return replacement.Dto;
    }

    public async Task RevokeRefreshTokenAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var tokenHash = HashToken(refreshToken);
        var token = await database.RefreshTokens.SingleOrDefaultAsync(
            item => item.TokenHash == tokenHash && item.RevokedAt == null,
            cancellationToken);
        if (token is null)
        {
            return;
        }

        token.RevokedAt = DateTimeOffset.UtcNow;
        AddAuditRecord(token.UserId, "auth.logout", "user", token.UserId, token.CreatedIp?.ToString(), token.UserAgent);
        await database.SaveChangesAsync(cancellationToken);
    }

    private Task<User?> LoadUserAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        LoadUsers().SingleOrDefaultAsync(user => user.EmailNormalized == normalizedEmail, cancellationToken);

    private Task<User?> LoadUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        LoadUsers().SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

    private IQueryable<User> LoadUsers() =>
        database.Users
            .Include(user => user.Roles)
                .ThenInclude(userRole => userRole.Role)
                    .ThenInclude(role => role.RolePermissions)
                        .ThenInclude(rolePermission => rolePermission.Permission);

    private (AuthSessionDto Dto, RefreshToken RefreshTokenEntity) CreateSession(
        User user,
        string? remoteIp,
        string? userAgent,
        DateTimeOffset now)
    {
        var roles = user.Roles.Select(userRole => userRole.Role.RoleKey)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(role => role, StringComparer.Ordinal)
            .ToArray();
        var permissions = user.Roles
            .SelectMany(userRole => userRole.Role.RolePermissions)
            .Select(rolePermission => rolePermission.Permission.PermissionKey)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(permission => permission, StringComparer.Ordinal)
            .ToArray();
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.DisplayName)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(permissions.Select(permission => new Claim("permission", permission)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = CreateRefreshToken();
        var refreshEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = HashToken(refreshToken),
            IssuedAt = now,
            ExpiresAt = now.AddDays(_options.RefreshTokenDays),
            CreatedIp = ParseIp(remoteIp),
            UserAgent = Truncate(userAgent, 512)
        };
        var userDto = new AuthUserDto(user.Id, user.Email, user.DisplayName, roles, permissions);
        return (new AuthSessionDto(accessToken, refreshToken, expiresAt, userDto), refreshEntity);
    }

    private void AddAuditRecord(
        Guid? actorId,
        string action,
        string entityType,
        Guid entityId,
        string? remoteIp,
        string? userAgent)
    {
        database.AuditLogs.Add(new AuditLog
        {
            ActorUserId = actorId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            SourceIp = ParseIp(remoteIp),
            UserAgent = Truncate(userAgent, 512)
        });
    }

    private static string CreateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private static System.Net.IPAddress? ParseIp(string? value) =>
        System.Net.IPAddress.TryParse(value, out var address) ? address : null;

    private static string? Truncate(string? value, int maxLength) =>
        string.IsNullOrEmpty(value) || value.Length <= maxLength ? value : value[..maxLength];
}
