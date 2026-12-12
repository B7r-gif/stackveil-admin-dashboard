using Microsoft.Extensions.Options;

namespace StackVeil.Infrastructure.Identity;

public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SigningKey) ||
            System.Text.Encoding.UTF8.GetByteCount(options.SigningKey) < 32)
        {
            failures.Add("Jwt:SigningKey must contain at least 32 UTF-8 bytes.");
        }

        if (options.AccessTokenMinutes is < 1 or > 60)
        {
            failures.Add("Jwt:AccessTokenMinutes must be between 1 and 60.");
        }

        if (options.RefreshTokenDays is < 1 or > 90)
        {
            failures.Add("Jwt:RefreshTokenDays must be between 1 and 90.");
        }

        if (options.MaxFailedLoginAttempts is < 3 or > 20)
        {
            failures.Add("Jwt:MaxFailedLoginAttempts must be between 3 and 20.");
        }

        if (options.LockoutMinutes is < 1 or > 1440)
        {
            failures.Add("Jwt:LockoutMinutes must be between 1 and 1440.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
