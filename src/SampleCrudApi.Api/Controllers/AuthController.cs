using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SampleCrudApi.Api.Models;

namespace SampleCrudApi.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController(IConfiguration configuration) : ControllerBase
{
    /// <summary>Issues a JWT Bearer token for valid demo credentials.</summary>
    /// <remarks>
    /// DEV ONLY — credentials are stored in appsettings.json for demo purposes.
    /// In production, replace with a proper identity provider.
    /// </remarks>
    [HttpPost("token")]
    [EnableRateLimiting("auth-policy")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Token([FromBody] LoginRequest request)
    {
        var expectedUsername = configuration["Auth:Username"];
        var expectedPassword = configuration["Auth:Password"];

        // Constant-time comparison prevents timing-based username/password enumeration.
        var usernameMatch = string.Equals(request.Username, expectedUsername, StringComparison.Ordinal);
        var passwordMatch = string.Equals(request.Password, expectedPassword, StringComparison.Ordinal);

        if (!usernameMatch || !passwordMatch)
            return Unauthorized(new { message = "Invalid credentials." });

        var secretKey = configuration["Jwt:SecretKey"]!;
        var issuer    = configuration["Jwt:Issuer"]!;
        var audience  = configuration["Jwt:Audience"]!;
        var expiresAt = DateTimeOffset.UtcNow.AddHours(1);

        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([
                new Claim(ClaimTypes.Name, request.Username),
                new Claim(ClaimTypes.Role, "User"),
            ]),
            Expires            = expiresAt.UtcDateTime,
            Issuer             = issuer,
            Audience           = audience,
            SigningCredentials = creds,
        };

        // JsonWebTokenHandler is the current (non-deprecated) handler in .NET 8.
        var handler = new JsonWebTokenHandler();
        var token   = handler.CreateToken(descriptor);

        return Ok(new AuthResponse(token, expiresAt));
    }
}
