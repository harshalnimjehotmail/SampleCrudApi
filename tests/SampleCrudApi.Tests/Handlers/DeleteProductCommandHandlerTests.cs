using FluentAssertions;
using Moq;
using SampleCrudApi.Application.Commands.DeleteProduct;
using SampleCrudApi.Application.Exceptions;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;
using Xunit;

namespace SampleCrudApi.Tests.Handlers;

public sealed class DeleteProductCommandHandlerTests
{
    private readonly Mock<IProductRepository> _repoMock = new();
    private readonly Mock<IDateTimeProvider> _clockMock = new();
    private readonly Mock<Microsoft.Extensions.Logging.ILogger<DeleteProductCommandHandler>> _loggerMock = new();
    private readonly DateTimeOffset _fixedNow = new(2026, 1, 3, 0, 0, 0, TimeSpan.Zero);

    public DeleteProductCommandHandlerTests()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(_fixedNow);
    }

    private DeleteProductCommandHandler CreateHandler() =>
        new(_repoMock.Object, _clockMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_ExistingProduct_SoftDeletesAndCallsRepository()
    {
        // Arrange
        var product = Product.Create("Widget", null, 5.00m, 10, "Tools", _fixedNow.AddDays(-1));
        _repoMock.Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _repoMock.Setup(r => r.SoftDeleteAsync(product, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new DeleteProductCommand(product.Id);

        // Act
        await CreateHandler().Handle(command, CancellationToken.None);

        // Assert: domain soft-delete was applied
        product.IsDeleted.Should().BeTrue();
        product.DeletedAt.Should().Be(_fixedNow);
        _repoMock.Verify(r => r.SoftDeleteAsync(product, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistentProduct_ThrowsNotFoundException()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        // Act
        Func<Task> act = async () => await CreateHandler().Handle(new DeleteProductCommand(id), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{id}*");
    }
}
