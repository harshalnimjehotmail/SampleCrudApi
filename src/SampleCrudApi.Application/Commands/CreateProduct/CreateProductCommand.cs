using MediatR;

namespace SampleCrudApi.Application.Commands.CreateProduct;

public sealed record CreateProductCommand(
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity,
    string Category) : IRequest<Guid>;
