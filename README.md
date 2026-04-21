# SampleCrudApi

A production-pattern .NET 8 / C# 12 REST API demonstrating CRUD operations with
**Clean Architecture**, **CQRS** (MediatR), **FluentValidation**, **JWT Bearer
authentication**, **.NET 8 Rate Limiting**, **SQLite + EF Core 8**, and a full
**xUnit** test suite.

---

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Project Structure](#project-structure)
3. [CQRS Request Flow](#cqrs-request-flow)
4. [Endpoints](#endpoints)
5. [Rate Limiting](#rate-limiting)
6. [Authentication](#authentication)
7. [Optimistic Concurrency](#optimistic-concurrency)
8. [Validation](#validation)
9. [Error Handling](#error-handling)
10. [How to Run](#how-to-run)
11. [How to Run Tests](#how-to-run-tests)
12. [Swagger / OpenAPI](#swagger--openapi)
13. [Health Check](#health-check)
14. [Configuration Reference](#configuration-reference)
15. [Production Hardening Checklist](#production-hardening-checklist)

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                        HTTP Clients                         │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│                      SampleCrudApi.Api                      │
│  Controllers  │  GlobalExceptionHandler  │  JWT / RateLimit │
└──────────────────────────┬──────────────────────────────────┘
                           │ MediatR.Send()
┌──────────────────────────▼──────────────────────────────────┐
│                  SampleCrudApi.Application                  │
│  Commands  │  Queries  │  Validators  │  Behaviors (pipeline)│
└──────────────────────────┬──────────────────────────────────┘
                           │ IProductRepository
┌──────────────────────────▼──────────────────────────────────┐
│                 SampleCrudApi.Infrastructure                 │
│  ProductRepository  │  AppDbContext  │  EF Core Migrations  │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│                  SampleCrudApi.Domain                       │
│  Product entity  │  ISoftDeletable  │  Domain interfaces    │
└─────────────────────────────────────────────────────────────┘
```

Dependencies flow **inward only** — outer layers depend on inner layers; inner
layers have no knowledge of outer layers.

---

## Project Structure

```
SampleCrudApi/
├── src/
│   ├── SampleCrudApi.Domain/          # Entities, interfaces, value objects
│   │   ├── Entities/Product.cs
│   │   └── Interfaces/
│   │       ├── IProductRepository.cs
│   │       ├── IDateTimeProvider.cs
│   │       └── ISoftDeletable.cs
│   │
│   ├── SampleCrudApi.Application/     # CQRS handlers, validators, DTOs
│   │   ├── Commands/
│   │   │   ├── CreateProduct/
│   │   │   ├── UpdateProduct/
│   │   │   └── DeleteProduct/
│   │   ├── Queries/
│   │   │   ├── GetProductById/
│   │   │   └── GetAllProducts/
│   │   ├── Behaviors/
│   │   │   ├── LoggingBehavior.cs
│   │   │   └── ValidationBehavior.cs
│   │   ├── DTOs/ProductDto.cs
│   │   └── Exceptions/
│   │
│   ├── SampleCrudApi.Infrastructure/  # EF Core, repositories, migrations
│   │   ├── Data/
│   │   │   ├── AppDbContext.cs
│   │   │   ├── Configurations/ProductConfiguration.cs
│   │   │   └── Migrations/
│   │   └── Repositories/ProductRepository.cs
│   │
│   └── SampleCrudApi.Api/             # ASP.NET Core host
│       ├── Controllers/
│       │   ├── AuthController.cs
│       │   └── ProductsController.cs
│       ├── Middleware/GlobalExceptionHandler.cs
│       └── Program.cs
│
└── tests/
    └── SampleCrudApi.Tests/           # xUnit + Moq + FluentAssertions
        ├── Handlers/                  # Unit tests for CQRS handlers
        ├── Validators/                # Unit tests for FluentValidation rules
        ├── Behaviors/                 # Unit tests for MediatR pipeline
        ├── Middleware/                # Unit tests for GlobalExceptionHandler
        ├── Controllers/               # Unit tests for AuthController
        └── Integration/               # WebApplicationFactory integration tests
```

---

## CQRS Request Flow

```
HTTP Request
    │
    ▼
[JWT Middleware] → 401 if token invalid
    │
    ▼
[Rate Limiter] → 429 if limit exceeded
    │
    ▼
Controller.Action()
    │
    └─► mediator.Send(command/query)
              │
              ▼
        [LoggingBehavior]        ← logs request start/end + duration
              │
              ▼
        [ValidationBehavior]     ← runs FluentValidation; throws AppValidationException on failure → 400
              │
              ▼
        [Handler]                ← business logic; calls repository
              │
              ▼
        [Repository]             ← EF Core + SQLite; throws NotFoundException → 404
                                                              DbUpdateConcurrencyException → 409
```

---

## Endpoints

All product endpoints require a valid `Authorization: Bearer <token>` header.

### Authentication

| Method | Path            | Auth | Description              |
|--------|-----------------|------|--------------------------|
| POST   | /api/auth/token | None | Get a JWT Bearer token   |

**Request body:**
```json
{
  "username": "demo",
  "password": "Demo@12345"
}
```

**Response 200:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiresAt": "2024-01-01T13:00:00+00:00"
}
```

---

### Products

| Method | Path                    | Auth     | Rate Policy  | Description                          |
|--------|-------------------------|----------|--------------|--------------------------------------|
| GET    | /api/products           | Required | read-policy  | Paginated list of products           |
| GET    | /api/products/{id}      | Required | read-policy  | Get a single product by ID           |
| POST   | /api/products           | Required | write-policy | Create a new product                 |
| PUT    | /api/products/{id}      | Required | write-policy | Replace an existing product          |
| DELETE | /api/products/{id}      | Required | write-policy | Soft-delete a product (returns 204)  |

#### GET /api/products — Query Parameters

| Parameter | Type  | Default | Validation         |
|-----------|-------|---------|--------------------|
| page      | int   | 1       | ≥ 1                |
| pageSize  | int   | 10      | 1–100 (inclusive)  |

**Response 200:**
```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "name": "Widget A",
      "description": "A helpful widget",
      "price": 9.99,
      "stockQuantity": 100,
      "category": "Electronics",
      "createdAt": "2024-01-01T12:00:00+00:00",
      "updatedAt": null
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 10
}
```

#### POST /api/products — Request Body

```json
{
  "name": "Widget A",
  "description": "Optional description",
  "price": 9.99,
  "stockQuantity": 100,
  "category": "Electronics"
}
```

**Response 201** — Location header contains URL of the new product.

#### PUT /api/products/{id} — Request Body

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "Widget A Updated",
  "description": "Updated description",
  "price": 14.99,
  "stockQuantity": 50,
  "category": "Electronics"
}
```

> The `id` in the body must match the `{id}` in the route, otherwise a 400 is returned.

**Response 200** — updated `ProductDto`.

#### DELETE /api/products/{id}

**Response 204** — no body. The product is soft-deleted (hidden from all queries,
`IsDeleted = true` stored in the database).

---

## Rate Limiting

Built using .NET 8's `Microsoft.AspNetCore.RateLimiting` middleware.  
All policies return **HTTP 429 Too Many Requests** with a `Retry-After: 30` header on rejection.

| Policy Name   | Algorithm     | Limit         | Window       | Applied To                        |
|---------------|---------------|---------------|--------------|-----------------------------------|
| auth-policy   | Fixed Window  | 5 req         | 1 minute     | POST /api/auth/token              |
| write-policy  | Fixed Window  | 10 req        | 30 seconds   | POST / PUT / DELETE /api/products |
| read-policy   | Sliding Window| 100 req       | 1 minute     | GET /api/products (all)           |
| Global        | Fixed Window  | 200 req/user  | 1 minute     | All endpoints (fallback)          |

The global limiter is partitioned by **authenticated username** or **IP address**.

> Rate limiting is **disabled** in the `Testing` environment to avoid interference with integration tests.

---

## Authentication

The API uses **JWT Bearer tokens** with HMAC-SHA256 signing.

1. `POST /api/auth/token` with demo credentials → receive `{ "token": "...", "expiresAt": "..." }`
2. Include the token on all product endpoints: `Authorization: Bearer <token>`
3. Tokens expire after **1 hour** (`ClockSkew = 0`).

> **Security note:** Demo credentials (`demo` / `Demo@12345`) and the JWT secret key are stored in `appsettings.json` for convenience only. In production, use environment variables or a secrets manager (Azure Key Vault, AWS Secrets Manager, etc.).

---

## Optimistic Concurrency

Products have a `RowVersion` column (`byte[]`, SQLite `BLOB`) configured as a
concurrency token with `HasDefaultValueSql("randomblob(8)")`.

- On every `UPDATE`, SQLite's trigger regenerates the `RowVersion`.
- EF Core automatically adds `WHERE RowVersion = @original` to all UPDATE/DELETE statements.
- If another request modified the row first, `DbUpdateConcurrencyException` is thrown → **HTTP 409 Conflict**.

---

## Validation

FluentValidation rules are enforced via the MediatR `ValidationBehavior` pipeline.
Validation errors return **HTTP 400 Bad Request**:

```json
{
  "title": "Validation Error",
  "status": 400,
  "extensions": {
    "errors": {
      "Name": ["Name is required.", "Name must not be whitespace."],
      "Price": ["Price must be greater than zero."]
    }
  }
}
```

### Create / Update rules

| Field         | Rules                                              |
|---------------|----------------------------------------------------|
| Name          | Required, not whitespace, max 200 chars            |
| Description   | Optional, max 1000 chars                           |
| Price         | Required, > 0                                      |
| StockQuantity | Required, ≥ 0                                     |
| Category      | Required, not whitespace, max 100 chars            |

---

## Error Handling

`GlobalExceptionHandler` (`IExceptionHandler`) maps all exceptions to RFC 7807 Problem Details:

| Exception                   | HTTP Status | Description                          |
|-----------------------------|-------------|--------------------------------------|
| AppValidationException      | 400         | FluentValidation failures            |
| NotFoundException           | 404         | Entity not found by ID               |
| DbUpdateConcurrencyException| 409         | Optimistic concurrency conflict      |
| Everything else             | 500         | Opaque error (logged at Error level) |

---

## How to Run

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Clone and run

```bash
git clone <repo-url>
cd SampleCrudApi

# Run with default (in-memory SQLite; no migration needed for dev)
dotnet run --project src/SampleCrudApi.Api
```

The API starts on `https://localhost:7xxx` and `http://localhost:5xxx` (ports shown in the terminal).

EF Core migrations are applied automatically at startup via `MigrateAsync()`.

### Override the JWT secret (recommended)

```bash
dotnet run --project src/SampleCrudApi.Api \
  --Jwt:SecretKey="your-strong-secret-32-chars-minimum"
```

Or set the environment variable:
```bash
export Jwt__SecretKey="your-strong-secret-32-chars-minimum"
dotnet run --project src/SampleCrudApi.Api
```

---

## How to Run Tests

```bash
dotnet test
```

Expected output:
```
Passed!  - Failed: 0, Passed: 59, Skipped: 0, Total: 59
```

### Test categories

| Category                            | Count | Type        |
|-------------------------------------|-------|-------------|
| CQRS Handler unit tests             | 13    | Unit        |
| FluentValidation validator tests    | 15    | Unit        |
| MediatR behavior pipeline tests     | 7     | Unit        |
| GlobalExceptionHandler tests        | 5     | Unit        |
| AuthController unit tests           | 3     | Unit        |
| Products API integration tests      | 7     | Integration |

Integration tests use `WebApplicationFactory<Program>` with an in-memory SQLite
database (persistent `SqliteConnection` per test class). The `Testing` environment
is set automatically; rate limiting and production HTTPS redirect are suppressed.

---

## Swagger / OpenAPI

Swagger UI is available **in Development only**:

```
https://localhost:{port}/swagger
```

The Swagger UI includes a Bearer token input so you can authenticate directly in
the browser:
1. Call `POST /api/auth/token` → copy the `token` value
2. Click **Authorize** → paste `<token>` (without `Bearer ` prefix)
3. All subsequent calls include the `Authorization` header automatically

---

## Health Check

```
GET /health
```

Returns `200 Healthy` when the database is reachable; `503 Unhealthy` otherwise.

---

## Configuration Reference

`src/SampleCrudApi.Api/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=products.db"
  },
  "Jwt": {
    "SecretKey": "dev-secret-key-change-in-production-32chars!!",
    "Issuer":    "SampleCrudApi",
    "Audience":  "SampleCrudApi.Clients"
  },
  "Auth": {
    "Username": "demo",
    "Password": "Demo@12345"
  }
}
```

| Key                        | Description                                      |
|----------------------------|--------------------------------------------------|
| ConnectionStrings:DefaultConnection | SQLite file path (empty = in-memory) |
| Jwt:SecretKey              | HMAC-SHA256 signing key (≥ 32 chars)            |
| Jwt:Issuer                 | JWT `iss` claim                                  |
| Jwt:Audience               | JWT `aud` claim                                  |
| Auth:Username              | Demo username for `/api/auth/token`              |
| Auth:Password              | Demo password for `/api/auth/token`              |

---

## Production Hardening Checklist

- [ ] **Rotate credentials** — replace `Auth:Username`, `Auth:Password`, and `Jwt:SecretKey` with strong secrets stored in a secrets manager (never in `appsettings.json`)
- [ ] **Use a real identity provider** — replace the demo auth endpoint with ASP.NET Core Identity, OAuth 2.0, or OIDC (e.g., Duende IdentityServer, Azure AD B2C)
- [ ] **Switch database** — replace SQLite with SQL Server, PostgreSQL, or another production-grade RDBMS; update the EF Core provider and connection string
- [ ] **Enable HTTPS** — ensure TLS is terminated at the load balancer or configure Kestrel certificates; remove `UseHttpsRedirection` if TLS is terminated upstream
- [ ] **Structured logging** — add a log sink (Serilog + Seq / Application Insights / ELK) for centralized log aggregation
- [ ] **Distributed rate limiting** — replace the in-process rate limiter with Redis-backed rate limiting for multi-instance deployments
- [ ] **CORS** — configure `UseCors` with an explicit allow-list for front-end origins
- [ ] **Observability** — add OpenTelemetry tracing and metrics (Prometheus / Grafana)
- [ ] **Soft-delete cleanup** — add a background job to permanently purge old soft-deleted records
- [ ] **Pagination cursor** — replace offset pagination with cursor-based pagination for large datasets
- [ ] **API versioning** — add Asp.Versioning for backward-compatible endpoint evolution
- [ ] **Container readiness** — add `/ready` and `/live` health probes for Kubernetes liveness/readiness checks
