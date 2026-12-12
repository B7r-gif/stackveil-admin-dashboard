using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StackVeil.Infrastructure.Persistence;

public sealed class StackVeilDesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<StackVeilDbContext>
{
    public StackVeilDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
                              ?? "Host=localhost;Database=stackveil";
        var options = new DbContextOptionsBuilder<StackVeilDbContext>()
            .UseNpgsql(connectionString, postgres =>
                postgres.MigrationsAssembly(typeof(StackVeilDbContext).Assembly.FullName))
            .Options;
        return new StackVeilDbContext(options);
    }
}
