using MediatR;

namespace SampleCrudApi.Application.Commands.DeleteProduct;

public sealed record DeleteProductCommand(Guid Id) : IRequest;
