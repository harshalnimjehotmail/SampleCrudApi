using Microsoft.EntityFrameworkCore;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;
using SampleCrudApi.Infrastructure.Data;

namespace SampleCrudApi.Infrastructure.Repositories;

internal sealed class ProductRepository(AppDbContext context) : IProductRepository
{
    // Read queries use AsNoTracking for performance — no change-tracking overhead.
    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetAllAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // Single queryable ensures consistent snapshot for count + items.
        var query = context.Products
            .AsNoTracking()
            .OrderBy(p => p.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        await context.Products.AddAsync(product, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        // Re-attach if not already tracked (possible with AsNoTracking reads).
        context.Products.Update(product);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task SoftDeleteAsync(Product product, CancellationToken cancellationToken = default)
    {
        // The domain method Product.SoftDelete() was already called by the handler.
        // Here we only persist that mutation.
        context.Products.Update(product);
        await context.SaveChangesAsync(cancellationToken);
    }
}
