using FluentAssertions;
using Moq;
using SampleCrudApi.Application.Commands.CreateProduct;
using SampleCrudApi.Application.Exceptions;
using SampleCrudApi.Domain.Entities;
using SampleCrudApi.Domain.Interfaces;
using Xunit;

namespace SampleCrudApi.Tests.Handlers;

public sealed class CreateProductCommandHandlerTests
{
    private readonly Mock<IProductRepository> _repoMock = new();
    private readonly Mock<IDateTimeProvider> _clockMock = new();
    private readonly Mock<Microsoft.Extensions.Logging.ILogger<CreateProductCommandHandler>> _loggerMock = new();
    private readonly DateTimeOffset _fixedNow = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public CreateProductCommandHandlerTests()
    {
        _clockMock.Setup(c => c.UtcNow).Returns(_fixedNow);
    }

    private CreateProductCommandHandler CreateHandler() =>
        new(_repoMock.Object, _clockMock.Object, _loggerMock.Object);

    [Fact]
    public async Task Handle_ValidCommand_CreatesProductAndReturnsId()
    {
        // Arrange
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var command = new CreateProductCommand("Widget", "A nice widget", 9.99m, 100, "Electronics");

        // Act
        var result = await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeEmpty();
        _repoMock.Verify(r => r.AddAsync(
            It.Is<Product>(p =>
                p.Name == "Widget" &&
                p.Price == 9.99m &&
                p.StockQuantity == 100 &&
                p.Category == "Electronics" &&
                p.CreatedAt == _fixedNow),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NullCommand_ThrowsArgumentNullException()
    {
        // Arrange
        var handler = CreateHandler();

        // Act
        Func<Task> act = async () => await handler.Handle(null!, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task Handle_CancellationTokenForwarded_ToRepository()
    {
        // Arrange
        var cts = new CancellationTokenSource();
        _repoMock.Setup(r => r.AddAsync(It.IsAny<Product>(), cts.Token)).Returns(Task.CompletedTask);

        var command = new CreateProductCommand("Widget", null, 1.00m, 0, "Tools");

        // Act
        await CreateHandler().Handle(command, cts.Token);

        // Assert
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Product>(), cts.Token), Times.Once);
    }
}
