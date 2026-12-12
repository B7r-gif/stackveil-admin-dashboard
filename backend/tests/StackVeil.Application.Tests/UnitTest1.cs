using StackVeil.Application.DTOs;
using StackVeil.Application.Validators;

namespace StackVeil.Application.Tests;

public sealed class RequestValidationTests
{
    [Fact]
    public void ProjectWriteValidator_RejectsInvalidProjectCodeAndDateRange()
    {
        var validator = new ProjectWriteDtoValidator();
        var request = new ProjectWriteDto(
            null,
            Guid.NewGuid(),
            "bad project code",
            "Test project",
            null,
            StackVeil.Domain.Enums.ProjectStatus.Active,
            new DateOnly(2026, 12, 12),
            new DateOnly(2026, 12, 11));

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ProjectWriteDto.ProjectCode));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ProjectWriteDto.TargetEndDate));
    }

    [Fact]
    public void PageRequest_ClampsPageAndPageSize()
    {
        var request = new PageRequest(Page: 0, PageSize: 500);

        Assert.Equal(1, request.NormalizedPage);
        Assert.Equal(100, request.NormalizedPageSize);
    }

    [Fact]
    public void InvoiceWriteValidator_RejectsInvalidCurrencyAndDatabaseOverflow()
    {
        var validator = new InvoiceWriteDtoValidator();
        var request = new InvoiceWriteDto(
            Guid.NewGuid(),
            null,
            "INV-001",
            "US",
            1_000_000_000_000m,
            0m,
            null);

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(InvoiceWriteDto.CurrencyCode));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(InvoiceWriteDto.Subtotal));
    }

    [Fact]
    public void CreateUserValidator_RequiresStrongMinimumPasswordAndAtLeastOneRole()
    {
        var validator = new CreateUserRequestValidator();
        var request = new CreateUserRequest("person@example.com", "A Person", "short", []);

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserRequest.Password));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CreateUserRequest.RoleKeys));
    }
}