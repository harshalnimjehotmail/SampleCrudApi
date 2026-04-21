namespace SampleCrudApi.Api.Models;

public sealed record LoginRequest(string Username, string Password);

public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAt);
