using MediatR;
using SampleCrudApi.Application.DTOs;

namespace SampleCrudApi.Application.Queries.GetProductById;

public sealed record GetProductByIdQuery(Guid Id) : IRequest<ProductDto>;
