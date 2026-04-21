using FluentAssertions;
using FluentValidation.Results;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using SampleCrudApi.Api.Middleware;
using SampleCrudApi.Application.Exceptions;
using System.Text.Json;
using Xunit;

namespace SampleCrudApi.Tests.Middleware;

public sealed class GlobalExceptionHandlerTests
{
    private readonly Mock<ILogger<GlobalExceptionHandler>> _loggerMock = new();

    private GlobalExceptionHandler CreateHandler() => new(_loggerMock.Object);

    private static DefaultHttpContext CreateHttpContext()
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        return ctx;
    }

    private static async Task<JsonDocument> ReadResponseBodyAsync(HttpContext ctx)
    {
        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(ctx.Response.Body);
        var json = await reader.ReadToEndAsync();
        return JsonDocument.Parse(json);
    }

    [Fact]
    public async Task TryHandleAsync_AppValidationException_Returns400()
    {
        // Arrange
        var ctx = CreateHttpContext();
        var failures = new List<ValidationFailure> { new("Name", "Name is required.") };
        var ex = new AppValidationException(failures);

        // Act
        var handled = await CreateHandler().TryHandleAsync(ctx, ex, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        ctx.Response.StatusCode.Should().Be(400);
        var doc = await ReadResponseBodyAsync(ctx);
        doc.RootElement.GetProperty("title").GetString().Should().Be("Validation Error");
        doc.RootElement.TryGetProperty("errors", out _).Should().BeTrue();
    }

    [Fact]
    public async Task TryHandleAsync_NotFoundException_Returns404()
    {
        // Arrange
        var ctx = CreateHttpContext();
        var ex = new NotFoundException("Product", Guid.NewGuid());

        // Act
        var handled = await CreateHandler().TryHandleAsync(ctx, ex, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        ctx.Response.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task TryHandleAsync_DbUpdateConcurrencyException_Returns409()
    {
        // Arrange
        var ctx = CreateHttpContext();
        var ex = new DbUpdateConcurrencyException("Concurrency conflict");

        // Act
        var handled = await CreateHandler().TryHandleAsync(ctx, ex, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        ctx.Response.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task TryHandleAsync_UnhandledException_Returns500WithOpaqueMessage()
    {
        // Arrange
        var ctx = CreateHttpContext();
        var ex = new InvalidOperationException("Internal detail that must not leak");

        // Act
        var handled = await CreateHandler().TryHandleAsync(ctx, ex, CancellationToken.None);

        // Assert
        handled.Should().BeTrue();
        ctx.Response.StatusCode.Should().Be(500);
        var doc = await ReadResponseBodyAsync(ctx);
        var detail = doc.RootElement.TryGetProperty("detail", out var d) ? d.GetString() : null;
        detail.Should().NotContain("Internal detail that must not leak");
        detail.Should().Be("An unexpected error occurred. Please try again later.");
    }

    [Fact]
    public async Task TryHandleAsync_UnhandledException_LogsError()
    {
        // Arrange
        var ctx = CreateHttpContext();
        var ex = new Exception("Something went wrong");

        // Act
        await CreateHandler().TryHandleAsync(ctx, ex, CancellationToken.None);

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                ex,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
