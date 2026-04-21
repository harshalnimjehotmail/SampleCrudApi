using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Domain.Entities;

public sealed class Product : ISoftDeletable
{
    // Private constructor forces use of the factory method.
    private Product() { }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    // ISoftDeletable — private-set; only mutated through domain methods.
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    // RowVersion for EF Core optimistic concurrency.
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>Factory method — sole creation path for a new Product.</summary>
    public static Product Create(
        string name,
        string? description,
        decimal price,
        int stockQuantity,
        string category,
        DateTimeOffset now)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            Price = price,
            StockQuantity = stockQuantity,
            Category = category,
            CreatedAt = now,
        };
    }

    /// <summary>Updates mutable fields; sets UpdatedAt to the provided timestamp.</summary>
    public void Update(
        string name,
        string? description,
        decimal price,
        int stockQuantity,
        string category,
        DateTimeOffset now)
    {
        Name = name;
        Description = description;
        Price = price;
        StockQuantity = stockQuantity;
        Category = category;
        UpdatedAt = now;
    }

    /// <summary>Marks the product as soft-deleted. Idempotent if already deleted.</summary>
    public void SoftDelete(DateTimeOffset now)
    {
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedAt = now;
    }
}
