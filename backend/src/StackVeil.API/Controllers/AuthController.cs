using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using StackVeil.Application.Abstractions;
using StackVeil.Application.DTOs;
using StackVeil.Infrastructure.Identity;

namespace StackVeil.API.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController(
    IAccountService accountService,
    IConfiguration configuration,
    IOptions<JwtOptions> jwtOptions) : ControllerBase
{
    private const string RefreshCookieName = "stackveil.refresh";

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Request origin is not allowed.");
        }

        var session = await accountService.LoginAsync(
            request.Email,
            request.Password,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);
        if (session is null)
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Email or password is incorrect.");
        }

        SetRefreshCookie(session.RefreshToken);
        return Ok(new AuthResponseDto(session.AccessToken, session.AccessTokenExpiresAt, session.User));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Request origin is not allowed.");
        }

        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var refreshToken))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Refresh session is missing.");
        }

        var session = await accountService.RefreshAsync(
            refreshToken,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            cancellationToken);
        if (session is null)
        {
            Response.Cookies.Delete(RefreshCookieName, CookieOptions());
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Refresh session is invalid or expired.");
        }

        SetRefreshCookie(session.RefreshToken);
        return Ok(new AuthResponseDto(session.AccessToken, session.AccessTokenExpiresAt, session.User));
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!HasTrustedOrigin())
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Request origin is not allowed.");
        }

        Request.Cookies.TryGetValue(RefreshCookieName, out var refreshToken);
        await accountService.RevokeRefreshTokenAsync(refreshToken, cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, CookieOptions());
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            return Unauthorized();
        }

        return Ok(new AuthUserDto(
            id,
            User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            User.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
            User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).Distinct().Order().ToArray(),
            User.FindAll("permission").Select(claim => claim.Value).Distinct().Order().ToArray()));
    }

    private bool HasTrustedOrigin()
    {
        var requestOrigin = Request.Headers.Origin.ToString();
        var configuredOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        return !string.IsNullOrWhiteSpace(requestOrigin) &&
               configuredOrigins.Contains(requestOrigin, StringComparer.OrdinalIgnoreCase);
    }

    private void SetRefreshCookie(string token) =>
        Response.Cookies.Append(RefreshCookieName, token, CookieOptions());

    private CookieOptions CookieOptions()
    {
        var configuredSameSite = configuration["Jwt:RefreshTokenCookieSameSite"];
        var sameSite = Enum.TryParse<SameSiteMode>(configuredSameSite, true, out var parsed)
            ? parsed
            : SameSiteMode.Lax;
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = sameSite,
            Path = "/api/auth",
            MaxAge = TimeSpan.FromDays(jwtOptions.Value.RefreshTokenDays),
            IsEssential = true
        };
    }
}

public sealed record AuthResponseDto(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    AuthUserDto User);
