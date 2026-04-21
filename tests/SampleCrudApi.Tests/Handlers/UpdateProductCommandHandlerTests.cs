using FluentAssertions;
using Moq;
using SampleCrudApi.Application.Commands.UpdateProduct;
using SampleCrudApi.Application.Exceptions;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;
using Xunit;

namespace SampleCrudApi.Tests.Handlers;

public sealed class UpdateProductCommandHandlerTests
{
    private readonly Mock<IProductRepository> _repoMock = new();
    private readonly Mock<IDateTimeProvider> _clockMock = new();
    private readonly Mock<Microsoft.Extensions.Logging.ILogger<UpdateProductCommandHandler>> _loggerMock = new();
    private readonly DateTimeOffset _fixedNow = new(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);

    public UpdateProductCommandHandlerTests()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(_fixedNow);
    }

    private UpdateProductCommandHandler CreateHandler() =>
        new(_repoMock.Object, _clockMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_ExistingProduct_UpdatesAndReturnsDto()
    {
        // Arrange
        var product = Product.Create("Old Name", null, 5.00m, 10, "Tools", _fixedNow.AddDays(-1));
        _repoMock.Setup(r => r.GetByIdAsync(product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _repoMock.Setup(r => r.UpdateAsync(product, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new UpdateProductCommand(product.Id, "New Name", "Desc", 10.00m, 20, "Hardware");

        // Act
        var result = await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        result.Name.Should().Be("New Name");
        result.Price.Should().Be(10.00m);
        result.UpdatedAt.Should().Be(_fixedNow);
        _repoMock.Verify(r => r.UpdateAsync(product, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NonExistentProduct_ThrowsNotFoundException()
    {
        // Arrange
        var id = Guid.NewGuid();
        _repoMock.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var command = new UpdateProductCommand(id, "Name", null, 1.00m, 0, "Cat");

        // Act
        Func<Task> act = async () => await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{id}*");
    }
}
