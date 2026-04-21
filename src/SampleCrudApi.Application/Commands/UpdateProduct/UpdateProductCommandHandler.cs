using MediatR;
using Microsoft.Extensions.Logging;
using SampleCrudApi.Application.DTOs;
using SampleCrudApi.Application.Exceptions;
using SampleCrudApi.Application.Mappings;
using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Application.Commands.UpdateProduct;

public sealed class UpdateProductCommandHandler(
    IProductRepository repository,
    IDateTimeProvider clock,
    ILogger<UpdateProductCommandHandler> logger)
    : IRequestHandler<UpdateProductCommand, ProductDto>
{
    public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var product = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Product), request.Id);

        product.Update(
            request.Name,
            request.Description,
            request.Price,
            request.StockQuantity,
            request.Category,
            clock.UtcNow);

        await repository.UpdateAsync(product, cancellationToken);

        logger.LogInformation("Product {ProductId} updated", product.Id);

        return product.ToDto();
    }
}
