using FluentAssertions;
using Moq;
using SampleCrudApi.Application.Queries.GetAllProducts;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;
using Xunit;

namespace SampleCrudApi.Tests.Handlers;

public sealed class GetAllProductsQueryHandlerTests
{
    private readonly Mock<IProductRepository> _repoMock = new();
    private readonly DateTimeOffset _fixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private GetAllProductsQueryHandler CreateHandler() => new(_repoMock.Object);

    [Fact]
    public async Task Handle_ReturnsPagedResult_WithCorrectMetadata()
    {
        // Arrange: 11 items, page 1, pageSize 10 → TotalPages = 2
        var products = Enumerable.Range(1, 10)
            .Select(i => Product.Create($"Product {i}", null, i * 1.00m, i, "Cat", _fixedNow))
            .ToList();

        _repoMock.Setup(r => r.GetAllAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Product>)products, 11));

        // Act
        var result = await CreateHandler().Handle(new GetAllProductsQuery(1, 10), CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(10);
        result.TotalCount.Should().Be(11);
        result.TotalPages.Should().Be(2);
        result.HasNextPage.Should().BeTrue();
        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_EmptyRepository_ReturnsTotalCountZero()
    {
        // Arrange
        _repoMock.Setup(r => r.GetAllAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Product>)[], 0));

        // Act
        var result = await CreateHandler().Handle(new GetAllProductsQuery(1, 10), CancellationToken.None);

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.HasNextPage.Should().BeFalse();
        result.HasPreviousPage.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_LastPage_HasPreviousPageTrue_HasNextPageFalse()
    {
        // Arrange: 10 total, page 2, pageSize 5
        var products = Enumerable.Range(6, 5)
            .Select(i => Product.Create($"Product {i}", null, i * 1.00m, i, "Cat", _fixedNow))
            .ToList();

        _repoMock.Setup(r => r.GetAllAsync(2, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(((IReadOnlyList<Product>)products, 10));

        // Act
        var result = await CreateHandler().Handle(new GetAllProductsQuery(2, 5), CancellationToken.None);

        // Assert
        result.TotalPages.Should().Be(2);
        result.HasPreviousPage.Should().BeTrue();
        result.HasNextPage.Should().BeFalse();
    }
}
