using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Infrastructure.Data;

/// <summary>
/// Used exclusively by EF Core tooling (dotnet ef migrations, dotnet ef database update).
/// Not used at runtime — the real DbContext is registered via AddInfrastructure().
/// </summary>
internal sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;

        return new AppDbContext(options, new DesignTimeDateTimeProvider());
    }

    private sealed class DesignTimeDateTimeProvider : IDateTimeProvider
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
