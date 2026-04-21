using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SampleCrudApi.Api.Middleware;
using SampleCrudApi.Application;
using SampleCrudApi.Infrastructure;
using SampleCrudApi.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ── Fail-fast: validate JWT secret before serving traffic ──────────────────
var jwtSecret = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("Jwt:SecretKey is not configured.");

if (jwtSecret.Length < 32)
    throw new InvalidOperationException("Jwt:SecretKey must be at least 32 characters.");

// ── Application + Infrastructure layers ────────────────────────────────────
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ── Controllers ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ── Exception handling + ProblemDetails ─────────────────────────────────────
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// ── JWT Bearer authentication ────────────────────────────────────────────────
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew                = TimeSpan.Zero,
        };
    });

builder.Services.AddAuthorization();

// ── Rate limiting ─────────────────────────────────────────────────────────────
builder.Services.AddRateLimiter(opts =>
{
    // All policies return 429 with Retry-After on rejection.
    opts.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        ctx.HttpContext.Response.Headers.RetryAfter = "30";
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new { status = 429, title = "Too Many Requests", detail = "Rate limit exceeded. Please slow down." },
            ct);
    };

    // Anti-brute-force on the auth endpoint.
    opts.AddFixedWindowLimiter("auth-policy", o =>
    {
        o.PermitLimit = 5;
        o.Window = TimeSpan.FromMinutes(1);
        o.QueueLimit = 0;
    });

    // Write operations: POST / PUT / DELETE.
    opts.AddFixedWindowLimiter("write-policy", o =>
    {
        o.PermitLimit = 10;
        o.Window = TimeSpan.FromSeconds(30);
        o.QueueLimit = 0;
    });

    // Read operations: GET.
    opts.AddSlidingWindowLimiter("read-policy", o =>
    {
        o.PermitLimit = 100;
        o.Window = TimeSpan.FromMinutes(1);
        o.SegmentsPerWindow = 6;
        o.QueueLimit = 0;
    });

    // Global fallback — partitioned by authenticated user or IP.
    opts.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var key = ctx.User.Identity?.Name
            ?? ctx.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 200,
            Window = TimeSpan.FromMinutes(1),
        });
    });
});

// ── Health checks ─────────────────────────────────────────────────────────────
builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

// ── Swagger / OpenAPI (Development only) ─────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opts =>
{
    opts.SwaggerDoc("v1", new OpenApiInfo
    {
        Title   = "Sample CRUD API",
        Version = "v1",
        Description = "A production-pattern .NET 8 CRUD API using CQRS, FluentValidation, JWT, and rate limiting.",
    });

    opts.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Enter your JWT token obtained from POST /api/auth/token",
    });

    opts.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id   = "Bearer",
                },
            },
            Array.Empty<string>()
        },
    });
});

// ─────────────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Apply EF Core migrations / schema at startup ──────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // EnsureCreated() generates SQLite-compatible schema with row-version triggers.
    // MigrateAsync() is used in real environments where migration history matters.
    if (app.Environment.IsEnvironment("Testing"))
        await db.Database.EnsureCreatedAsync();
    else
        await db.Database.MigrateAsync();
}

// ── Middleware pipeline (order is significant) ────────────────────────────────
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Sample CRUD API v1"));
}
else
{
    // HSTS in non-development only (browsers remember HTTPS-only after first visit).
    app.UseHsts();
}

app.UseHttpsRedirection();

// Trust X-Forwarded-For / X-Forwarded-Proto from reverse proxies.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
});

app.UseAuthentication();
app.UseAuthorization();

// Skip rate limiting in Testing environment to avoid interfering with integration tests.
if (!app.Environment.IsEnvironment("Testing"))
    app.UseRateLimiter();

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();

// Partial class declaration makes Program accessible to WebApplicationFactory in tests.
public partial class Program { }
