using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Application.DTOs;

namespace SampleCrudApi.Application.Mappings;

internal static class ProductMappings
{
    internal static ProductDto ToDto(this Product product) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Price,
        product.StockQuantity,
        product.Category,
        product.CreatedAt,
        product.UpdatedAt);
}
