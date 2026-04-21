using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SampleCrudApi.Domain.Entities;

namespace SampleCrudApi.Infrastructure.Data.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Description)
            .HasMaxLength(1000);

        builder.Property(p => p.Price)
            .IsRequired()
            .HasPrecision(18, 4);

        builder.Property(p => p.StockQuantity)
            .IsRequired();

        builder.Property(p => p.Category)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.CreatedAt)
            .IsRequired()
            // Store as ISO 8601 string so SQLite can sort the TEXT column
            // lexicographically (ISO 8601 strings are chronologically sortable).
            .HasConversion(
                v => v.ToString("O"),
                v => DateTimeOffset.Parse(v));

        // Optimistic concurrency token.
        // HasDefaultValueSql is required for SQLite: EF Core omits the column from
        // INSERT (because IsRowVersion → ValueGeneratedOnAddOrUpdate), so SQLite
        // must generate the initial value via its DEFAULT expression.
        builder.Property(p => p.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken()
            .HasDefaultValueSql("randomblob(8)");

        // Global query filter — all queries automatically exclude soft-deleted rows.
        builder.HasQueryFilter(p => !p.IsDeleted);

        // Index to support the global query filter efficiently.
        builder.HasIndex(p => p.IsDeleted)
            .HasDatabaseName("IX_Products_IsDeleted");

        // Composite index for sorted pagination queries.
        builder.HasIndex(p => new { p.IsDeleted, p.CreatedAt })
            .HasDatabaseName("IX_Products_IsDeleted_CreatedAt");
    }
}
