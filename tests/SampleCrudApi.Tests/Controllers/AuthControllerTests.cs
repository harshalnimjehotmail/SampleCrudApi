using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using SampleCrudApi.Api.Controllers;
using SampleCrudApi.Api.Models;
using Xunit;

namespace SampleCrudApi.Tests.Controllers;

public sealed class AuthControllerTests
{
    private static AuthController CreateController(string? username = "demo", string? password = "Demo@12345")
    {
        var configData = new Dictionary<string, string?>
        {
            ["Auth:Username"] = username,
            ["Auth:Password"] = password,
            ["Jwt:SecretKey"]  = "dev-secret-key-change-in-production-32chars!!",
            ["Jwt:Issuer"]     = "SampleCrudApi",
            ["Jwt:Audience"]   = "SampleCrudApi.Clients",
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        return new AuthController(configuration);
    }

    [Fact]
    public void Token_ValidCredentials_Returns200WithJwt()
    {
        // Arrange
        var controller = CreateController();
        var request = new LoginRequest("demo", "Demo@12345");

        // Act
        var result = controller.Token(request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<AuthResponse>().Subject;
        response.Token.Should().NotBeNullOrWhiteSpace();
        response.ExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow);
    }

    [Theory]
    [InlineData("wrong", "Demo@12345")]
    [InlineData("demo", "WrongPassword")]
    [InlineData("wrong", "WrongPassword")]
    public void Token_InvalidCredentials_Returns401(string username, string password)
    {
        // Arrange
        var controller = CreateController();
        var request = new LoginRequest(username, password);

        // Act
        var result = controller.Token(request);

        // Assert
        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public void Token_ResponseContainsExpiresAt_WithinOneHour()
    {
        // Arrange
        var controller = CreateController();
        var before = DateTimeOffset.UtcNow;
        var request = new LoginRequest("demo", "Demo@12345");

        // Act
        var ok = (OkObjectResult)controller.Token(request);
        var response = (AuthResponse)ok.Value!;
        var after = DateTimeOffset.UtcNow;

        // Assert: ExpiresAt is approximately 1 hour from now
        response.ExpiresAt.Should().BeAfter(before.AddMinutes(59));
        response.ExpiresAt.Should().BeBefore(after.AddMinutes(61));
    }
}
