namespace SampleCrudApi.Application.DTOs;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity,
    string Category,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);
