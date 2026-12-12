using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackVeil.Domain.Enums;
using System.Text.Json;

namespace StackVeil.API.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public ApiFactory()
    {
        var settings = new Dictionary<string, string>
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Testing",
            ["ConnectionStrings__Default"] = "Host=localhost;Database=stackveil_test;Username=test;Password=test",
            ["Cors__AllowedOrigins__0"] = "http://localhost:5173",
            ["Database__ApplyMigrationsOnStartup"] = "false",
            ["Jwt__Issuer"] = "StackVeil.Tests",
            ["Jwt__Audience"] = "StackVeil.Tests.Web",
            ["Jwt__SigningKey"] = new string('t', 64),
            ["Jwt__AccessTokenMinutes"] = "10",
            ["Jwt__RefreshTokenDays"] = "14"
        };
        foreach (var (name, value) in settings)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }
}

public sealed class ApiPipelineTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public void ApiJson_UsesStringValuesForEnums()
    {
        var options = factory.Services
            .GetRequiredService<IOptions<Microsoft.AspNetCore.Mvc.JsonOptions>>()
            .Value.JsonSerializerOptions;

        var serialized = JsonSerializer.Serialize(TaskItemStatus.InProgress, options);
        var deserialized = JsonSerializer.Deserialize<TaskItemStatus>("\"InProgress\"", options);

        Assert.Equal("\"InProgress\"", serialized);
        Assert.Equal(TaskItemStatus.InProgress, deserialized);
    }

    [Fact]
    public async Task DashboardEndpoint_RequiresAuthentication()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/dashboard/summary");

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LivenessEndpoint_DoesNotRequireDatabaseAccess()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }
}