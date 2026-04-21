using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;
using SampleCrudApi.Application.Behaviors;
using Xunit;

namespace SampleCrudApi.Tests.Behaviors;

public sealed class LoggingBehaviorTests
{
    public sealed record TestRequest(string Value) : IRequest<string>;

    private static LoggingBehavior<TestRequest, string> CreateBehavior(
        ILogger<LoggingBehavior<TestRequest, string>> logger) =>
        new(logger);

    [Fact]
    public async Task Handle_SuccessfulRequest_LogsInformation()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<LoggingBehavior<TestRequest, string>>>();
        var behavior = CreateBehavior(loggerMock.Object);

        // Act
        var result = await behavior.Handle(
            new TestRequest("test"),
            () => Task.FromResult("ok"),
            CancellationToken.None);

        // Assert
        result.Should().Be("ok");
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("TestRequest")),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_ThrowingHandler_LogsError_AndRethrows()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<LoggingBehavior<TestRequest, string>>>();
        var behavior = CreateBehavior(loggerMock.Object);
        var expectedException = new InvalidOperationException("Test failure");

        // Act
        Func<Task> act = async () => await behavior.Handle(
            new TestRequest("test"),
            () => throw expectedException,
            CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Test failure");

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("TestRequest")),
                expectedException,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_DoesNotSwallowException()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<LoggingBehavior<TestRequest, string>>>();
        var behavior = CreateBehavior(loggerMock.Object);

        // Act
        Func<Task> act = async () => await behavior.Handle(
            new TestRequest("test"),
            () => throw new ApplicationException("original"),
            CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ApplicationException>().WithMessage("original");
    }
}
