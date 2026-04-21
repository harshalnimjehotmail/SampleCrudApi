using FluentAssertions;
using Moq;
using SampleCrudApi.Application.Exceptions;
using SampleCrudApi.Application.Queries.GetProductById;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;
using Xunit;

namespace SampleCrudApi.Tests.Handlers;

public sealed class GetProductByIdQueryHandlerTests
{
    private readonly Mock<IProductRepository> _repoMock = new();
    private readonly DateTimeOffset _fixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private GetProductByIdQueryHandler CreateHandler() => new(_repoMock.Object);

    [Fact]
    public async Task Handle_ExistingProduct_ReturnsDto()
    {
        // Arrange
        var product = Product.Create("Widget", "Desc", 9.99m, 5, "Electronics", _fixedNow);
        _repoMock.Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        // Act
        var result = await CreateHandler().Handle(new GetProductByIdQuery(product.Id), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(product.Id);
        result.Name.Should().Be("Widget");
        result.Price.Should().Be(9.99m);
    }

    [Fact]
    public async Task Handle_NonExistentProduct_ThrowsNotFoundException()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        // Act
        Func<Task> act = async () => await CreateHandler().Handle(new GetProductByIdQuery(id), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{id}*");
    }

    [Fact]
    public async Task Handle_RepositoryCalledExactlyOnce()
    {
        // Arrange
        var product = Product.Create("Widget", null, 1.00m, 1, "Tools", _fixedNow);
        _repoMock.Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        // Act
        await CreateHandler().Handle(new GetProductByIdQuery(product.Id), CancellationToken.None);

        // Assert
        _repoMock.Verify(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()), Times.Once);
    }
}
