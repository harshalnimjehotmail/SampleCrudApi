using MediatR;
using SampleCrudApi.Application.DTOs;
using SampleCrudApi.Application.Exceptions;
using SampleCrudApi.Application.Mappings;
using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Application.Queries.GetProductById;

public sealed class GetProductByIdQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<ProductDto> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var product = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Product), request.Id);

        return product.ToDto();
    }
}
