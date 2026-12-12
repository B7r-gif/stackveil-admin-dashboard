using Microsoft.EntityFrameworkCore;
using StackVeil.Domain.Entities;
using StackVeil.Domain.Enums;
using StackVeil.Infrastructure.Persistence;

namespace StackVeil.Infrastructure.Tests;

public sealed class PersistenceModelTests
{
    [Fact]
    public void ProjectStatus_UsesSchemaCompatibleSnakeCaseValues()
    {
        var options = new DbContextOptionsBuilder<StackVeilDbContext>()
            .UseNpgsql("Host=localhost;Database=stackveil;Username=test;Password=test")
            .Options;
        using var context = new StackVeilDbContext(options);
        var status = context.Model.FindEntityType(typeof(Project))!.FindProperty(nameof(Project.Status))!;

        Assert.Equal("on_hold", status.GetValueConverter()!.ConvertToProvider(ProjectStatus.OnHold));
    }
}