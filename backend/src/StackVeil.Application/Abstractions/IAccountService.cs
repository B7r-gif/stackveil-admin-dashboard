using StackVeil.Application.DTOs;

namespace StackVeil.Application.Abstractions;

public interface IAccountService
{
    Task<AuthSessionDto?> LoginAsync(
        string email,
        string password,
        string? remoteIp,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<AuthSessionDto?> RefreshAsync(
        string refreshToken,
        string? remoteIp,
        string? userAgent,
        CancellationToken cancellationToken);

    Task RevokeRefreshTokenAsync(string? refreshToken, CancellationToken cancellationToken);
}
