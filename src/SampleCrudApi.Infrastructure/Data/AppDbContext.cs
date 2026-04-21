using Microsoft.EntityFrameworkCore;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Infrastructure.Data;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IDateTimeProvider clock)
    : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // Override both sync and async to ensure soft-delete is never bypassed.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        InterceptSoftDeletes();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        InterceptSoftDeletes();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void InterceptSoftDeletes()
    {
        var now = clock.UtcNow;
        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>()
                     .Where(e => e.State == EntityState.Deleted))
        {
            // Flip to Modified and apply the domain soft-delete.
            entry.State = EntityState.Modified;
            if (entry.Entity is Product product)
                product.SoftDelete(now);
        }
    }
}
