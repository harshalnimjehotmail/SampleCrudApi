using MediatR;
using SampleCrudApi.Application.DTOs;

namespace SampleCrudApi.Application.Commands.UpdateProduct;

public sealed record UpdateProductCommand(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity,
    string Category) : IRequest<ProductDto>;
