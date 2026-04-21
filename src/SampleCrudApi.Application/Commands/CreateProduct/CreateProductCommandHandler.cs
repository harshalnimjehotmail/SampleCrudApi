using MediatR;
using Microsoft.Extensions.Logging;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Application.Commands.CreateProduct;

public sealed class CreateProductCommandHandler(
    IProductRepository repository,
    IDateTimeProvider clock,
    ILogger<CreateProductCommandHandler> logger)
    : IRequestHandler<CreateProductCommand, Guid>
{
    public async Task<Guid> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var product = Product.Create(
            request.Name,
            request.Description,
            request.Price,
            request.StockQuantity,
            request.Category,
            clock.UtcNow);

        await repository.AddAsync(product, cancellationToken);

        logger.LogInformation("Product created with Id {ProductId}", product.Id);

        return product.Id;
    }
}
