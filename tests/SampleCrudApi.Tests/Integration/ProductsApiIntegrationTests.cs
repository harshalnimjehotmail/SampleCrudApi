using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SampleCrudApi.Infrastructure.Data;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace SampleCrudApi.Tests.Integration;

/// <summary>
/// Integration tests using <see cref="WebApplicationFactory{T}"/> with an in-memory SQLite database.
/// Rate limiting is disabled for the test environment via a custom configuration override.
/// </summary>
public sealed class ProductsApiIntegrationTests : IClassFixture<ProductsApiIntegrationTests.ApiFactory>
{
    public sealed class ApiFactory : WebApplicationFactory<Program>, IDisposable
    {
        // Keep one connection open for the factory lifetime so the in-memory DB persists.
        private readonly SqliteConnection _connection = new("DataSource=:memory:");

        public ApiFactory()
        {
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                // Remove both the AppDbContext and its options registrations.
                var toRemove = services
                    .Where(d =>
                        d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                        d.ServiceType == typeof(AppDbContext))
                    .ToList();
                foreach (var d in toRemove)
                    services.Remove(d);

                // Register connection as singleton so the DbContext factory can resolve it.
                services.AddSingleton(_connection);

                // Share the persistent connection — in-memory DB survives across requests.
                services.AddDbContext<AppDbContext>((sp, options) =>
                    options.UseSqlite(sp.GetRequiredService<SqliteConnection>()));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                _connection.Dispose();
        }
    }

    private readonly ApiFactory _factory;

    public ProductsApiIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // ─── Token helper ──────────────────────────────────────────────────────────

    private async Task<string> GetJwtTokenAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/token",
            new { Username = "demo", Password = "Demo@12345" });
        response.EnsureSuccessStatusCode();

        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
        return doc.GetProperty("token").GetString()!;
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        var token = await GetJwtTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // ─── Auth endpoint ─────────────────────────────────────────────────────────

    [Fact]
    public async Task POST_AuthToken_ValidCredentials_Returns200WithToken()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/token",
            new { Username = "demo", Password = "Demo@12345" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
        doc.GetProperty("token").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task POST_AuthToken_InvalidCredentials_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/token",
            new { Username = "wrong", Password = "Wrong" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ─── Products CRUD happy path ──────────────────────────────────────────────

    [Fact]
    public async Task GET_Products_Unauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/products");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task POST_Product_Authenticated_Returns201()
    {
        var client = await CreateAuthenticatedClientAsync();

        var payload = new
        {
            Name = "Integration Test Widget",
            Description = "Created by integration test",
            Price = 19.99m,
            StockQuantity = 50,
            Category = "Test",
        };

        var response = await client.PostAsJsonAsync("/api/products", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
        doc.GetProperty("name").GetString().Should().Be("Integration Test Widget");
        doc.GetProperty("price").GetDecimal().Should().Be(19.99m);
    }

    [Fact]
    public async Task Full_CRUD_HappyPath()
    {
        var client = await CreateAuthenticatedClientAsync();

        // Create
        var createPayload = new
        {
            Name = "CRUD Widget",
            Description = (string?)null,
            Price = 5.00m,
            StockQuantity = 10,
            Category = "General",
        };
        var createResponse = await client.PostAsJsonAsync("/api/products", createPayload);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetString()!;

        // Read by Id
        var getResponse = await client.GetAsync($"/api/products/{id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadFromJsonAsync<JsonElement>();
        fetched.GetProperty("name").GetString().Should().Be("CRUD Widget");

        // Update
        var updatePayload = new
        {
            Id = Guid.Parse(id),
            Name = "Updated Widget",
            Description = "Updated desc",
            Price = 9.99m,
            StockQuantity = 20,
            Category = "Updated",
        };
        var updateResponse = await client.PutAsJsonAsync($"/api/products/{id}", updatePayload);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        updated.GetProperty("name").GetString().Should().Be("Updated Widget");

        // List: should appear in results
        var listResponse = await client.GetAsync("/api/products?page=1&pageSize=50");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        list.GetProperty("totalCount").GetInt32().Should().BeGreaterThanOrEqualTo(1);

        // Delete
        var deleteResponse = await client.DeleteAsync($"/api/products/{id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Read after delete: 404
        var afterDeleteResponse = await client.GetAsync($"/api/products/{id}");
        afterDeleteResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GET_Product_NonExistentId_Returns404()
    {
        var client = await CreateAuthenticatedClientAsync();
        var response = await client.GetAsync($"/api/products/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task POST_Product_InvalidPayload_Returns400WithErrors()
    {
        var client = await CreateAuthenticatedClientAsync();

        var payload = new
        {
            Name = "",             // invalid
            Price = -1m,           // invalid
            StockQuantity = -5,    // invalid
            Category = "",         // invalid
        };

        var response = await client.PostAsJsonAsync("/api/products", payload);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
        doc.TryGetProperty("errors", out _).Should().BeTrue();
    }
}
