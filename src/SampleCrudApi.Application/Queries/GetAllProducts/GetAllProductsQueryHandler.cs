using MediatR;
using SampleCrudApi.Application.DTOs;
using SampleCrudApi.Application.Mappings;
using SampleCrudApi.Domain.Interfaces;

namespace SampleCrudApi.Application.Queries.GetAllProducts;

public sealed class GetAllProductsQueryHandler(IProductRepository repository)
    : IRequestHandler<GetAllProductsQuery, PagedResult<ProductDto>>
{
    public async Task<PagedResult<ProductDto>> Handle(
        GetAllProductsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (items, totalCount) = await repository.GetAllAsync(request.Page, request.PageSize, cancellationToken);

        return new PagedResult<ProductDto>
        {
            Items = [.. items.Select(p => p.ToDto())],
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize,
        };
    }
}
