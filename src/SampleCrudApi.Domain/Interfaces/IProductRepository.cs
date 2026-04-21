using SampleCrudApi.Domain.Entities;

namespace SampleCrudApi.Domain.Interfaces;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetAllAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    Task UpdateAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>Persists the soft-delete state already applied via <see cref="Product.SoftDelete"/>.</summary>
    Task SoftDeleteAsync(Product product, CancellationToken cancellationToken = default);
}
