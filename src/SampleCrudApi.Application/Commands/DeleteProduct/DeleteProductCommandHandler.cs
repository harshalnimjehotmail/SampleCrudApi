using MediatR;
using Microsoft.Extensions.Logging;
using SampleCrudApi.Application.Exceptions;
using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Application.Commands.DeleteProduct;

public sealed class DeleteProductCommandHandler(
    IProductRepository repository,
    IDateTimeProvider clock,
    ILogger<DeleteProductCommandHandler> logger)
    : IRequestHandler<DeleteProductCommand>
{
    public async Task Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var product = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Product), request.Id);

        product.SoftDelete(clock.UtcNow);

        await repository.SoftDeleteAsync(product, cancellationToken);

        logger.LogInformation("Product {ProductId} soft-deleted", product.Id);
    }
}
