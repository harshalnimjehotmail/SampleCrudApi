using MediatR;
using SampleCrudApi.Application.DTOs;

namespace SampleCrudApi.Application.Queries.GetAllProducts;

public sealed record GetAllProductsQuery(int Page = 1, int PageSize = 10) : IRequest<PagedResult<ProductDto>>;
