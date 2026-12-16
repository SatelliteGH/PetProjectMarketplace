# PetProject Marketplace API

Backend API for a small marketplace (buyers and sellers) built with ASP.NET Core Minimal APIs.

Features: JWT auth + RBAC, product catalog, carts, orders with stock reservation and idempotency,
durable order notifications, buyer/seller chat, SignalR realtime updates, Redis caching,
OpenTelemetry metrics and structured logging.

## Stack

- .NET 10 / ASP.NET Core Minimal APIs
- PostgreSQL 17 + EF Core 10 (Npgsql)
- Redis 8
- SignalR
- JWT Bearer + permission-based authorization
- FluentValidation
- OpenTelemetry, Prometheus, Grafana, Serilog
- NUnit, NSubstitute, Testcontainers, NetArchTest

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker Desktop (for PostgreSQL, Redis and integration tests)
- `dotnet-ef` tool:

```bash
dotnet tool install --global dotnet-ef
```

## Getting started

1. Start infrastructure:

```bash
docker compose up -d
```

This starts PostgreSQL (`localhost:5432`), Redis (`localhost:6379`),
Prometheus (`localhost:9090`) and Grafana (`localhost:3000`).

2. Configure the JWT secret (stored in user secrets, not in the repo):

```bash
cd PetProject.API
dotnet user-secrets set "Jwt:SecretKey" "<at-least-32-characters-long-secret>"
```

3. Apply database migrations:

```bash
dotnet ef database update --project PetProject.API
```

4. Run the API:

```bash
dotnet run --project PetProject.API
```

The API listens on `http://localhost:5235`.

## Useful URLs

| URL | Description |
| --- | --- |
| `http://localhost:5235/swagger` | Swagger UI |
| `http://localhost:5235/openapi/v1.json` | OpenAPI document |
| `http://localhost:5235/metrics` | Prometheus metrics |
| `http://localhost:5235/dev/signalr.html` | Dev SignalR client (Development only) |
| `ws://localhost:5235/hubs/orders` | Order notifications hub |
| `ws://localhost:5235/hubs/chat` | Chat hub |
| `http://localhost:3000` | Grafana (default admin/admin) |

## Authentication

In Development you can get a token without registering:

```http
POST http://localhost:5235/dev/auth/login-as/Buyer
```

Available roles: `Buyer`, `Seller`. The response contains `accessToken`.
Paste it into Swagger UI via the **Authorize** button.

Regular flow: `POST /api/users/register` then `POST /api/users/login`.

## Tests

Run fast unit tests (no Docker required):

```bash
dotnet test PetProject.Tests --filter "TestCategory!=Integration"
```

Run everything, including PostgreSQL integration tests via Testcontainers
(Docker Desktop must be running):

```bash
dotnet test PetProject.Tests
```

## Project structure

```text
PetProject.API/
  Bootstrap/          Application composition (DI, endpoints, OpenAPI, Serilog)
  Common/             Shared helpers, cursor pagination, route constants
  Domain/             Entities and domain exceptions
  Features/           Vertical slices: Products, Carts, Categories, Orders, Chat, Users
  Infrastructure/     EF Core, authentication, authorization, caching, errors, logging
  Observability/      ActivitySource and Meter definitions
  Migrations/         EF Core migrations

PetProject.Tests/
  Architecture/       Layer and module boundary tests (NetArchTest)
  Features/           Handler, validator and notifier tests
  Infrastructure/     PostgreSQL test database helpers
```

## Notes

- Connection string and Redis address for local development are in `appsettings.json` and `Program.cs`.
- Database migrations are applied manually; the app does not migrate on startup.
- Integration tests require a running Docker daemon.
