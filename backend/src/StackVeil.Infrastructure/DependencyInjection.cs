using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackVeil.Application.Abstractions;
using StackVeil.Domain.Entities;
using StackVeil.Infrastructure.Identity;
using StackVeil.Infrastructure.Persistence;
using StackVeil.Infrastructure.Services;

namespace StackVeil.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Configure(options =>
            {
                options.Issuer = configuration["Jwt:Issuer"] ?? string.Empty;
                options.Audience = configuration["Jwt:Audience"] ?? string.Empty;
                options.SigningKey = configuration["Jwt:SigningKey"] ?? string.Empty;
                options.AccessTokenMinutes = ReadInt(configuration, "Jwt:AccessTokenMinutes", 10);
                options.RefreshTokenDays = ReadInt(configuration, "Jwt:RefreshTokenDays", 14);
                options.MaxFailedLoginAttempts = ReadInt(configuration, "Jwt:MaxFailedLoginAttempts", 5);
                options.LockoutMinutes = ReadInt(configuration, "Jwt:LockoutMinutes", 15);
            })
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.Configure<DemoSeedOptions>(options =>
        {
            options.Enabled = bool.TryParse(configuration["DemoSeed:Enabled"], out var enabled) && enabled;
            options.AdminEmail = configuration["DemoSeed:AdminEmail"] ?? "admin@stackveil.local";
            options.AdminPassword = configuration["DemoSeed:AdminPassword"] ?? string.Empty;
        });

        var connectionString = configuration.GetConnectionString("Default");
        services.AddDbContext<StackVeilDbContext>(options =>
            options.UseNpgsql(
                    connectionString,
                    postgres => postgres.MigrationsAssembly(typeof(StackVeilDbContext).Assembly.FullName)));
        services.AddScoped<IStackVeilDbContext>(provider => provider.GetRequiredService<StackVeilDbContext>());
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<DatabaseSeeder>();
        return services;
    }

    private static int ReadInt(IConfiguration configuration, string key, int fallback) =>
        int.TryParse(configuration[key], out var value) ? value : fallback;
}
