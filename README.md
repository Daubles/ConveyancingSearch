# Conveyancing Search

Search for conveyancing solicitors by city

The solution follows a clean architecture layout. Dependencies point inwards: Api → Infrastructure → Application → Domain.
The application projects live in `src/` and their tests in `tests/`:

```
src/
  ConveyancingSearch.Domain
  ConveyancingSearch.Application
  ConveyancingSearch.Infrastructure
  ConveyancingSearch.Api
  ConveyancingSearch.Client
tests/
  ConveyancingSearch.<Layer>.UnitTests, .IntegrationTests, .FunctionalTests, ArchitectureTests
```

| Project | What it is |
|---|---|
| `ConveyancingSearch.Domain` | Core types with no dependencies: locations, conveyancer listings, search queries and history snapshots.
| `ConveyancingSearch.Application` | Use cases (searching, recording history, flagging new conveyancers), DTOs, and the interfaces (`IConveyancerProvider`, `ISearchHistoryRepository`) that outer layers implement.
| `ConveyancingSearch.Infrastructure` | Implementations of those interfaces: the solicitors.com scraper, EF Core/PostgreSQL persistence and migrations, and caching.
| `ConveyancingSearch.Api` | ASP.NET Core minimal API (.NET 10). Composes the layers and exposes the HTTP endpoints.
| `ConveyancingSearch.Client` | React + TypeScript app built with Vite. Talks to the API through `/api`.

EF Core migrations live in the Infrastructure project. To add one:

```bash
dotnet ef migrations add <Name> --project src/ConveyancingSearch.Infrastructure --startup-project src/ConveyancingSearch.Api --output-dir Persistence/Migrations
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 24 or later (the version the Docker image builds with)
- A trusted HTTPS development certificate for the API:

  ```bash
  dotnet dev-certs https --trust
  ```

- [Docker](https://www.docker.com/), for the PostgreSQL database



## Tests

Tests live under `tests/`, one project per layer, mirroring the clean architecture layout:

| Project | What it covers |
|---|---|
| `ConveyancingSearch.Domain.UnitTests` | `Result`/`Error`, snapshot weeks, location display names.
| `ConveyancingSearch.Application.UnitTests` | Search fan-out, partial failures, caching, history fallback, new-branch flagging and request validation, with providers and the repository substituted.
| `ConveyancingSearch.Infrastructure.UnitTests` | The solicitors.com scraper against stubbed HTTP responses: URL building, parsing, branch keys and error handling.
| `ConveyancingSearch.Infrastructure.IntegrationTests` | The history repository and migrations against a real PostgreSQL container.
| `ConveyancingSearch.Api.UnitTests` | Error-to-status mapping, the validation filter and the global exception handler.
| `ConveyancingSearch.Api.FunctionalTests` | The whole API in memory (`WebApplicationFactory`) against PostgreSQL, with the scraper replaced by a fake provider.
| `ConveyancingSearch.ArchitectureTests` | The dependency rule (Api → Infrastructure → Application → Domain) and naming conventions.

The integration and functional tests start PostgreSQL with Testcontainers, so Docker must be running. From the solution
folder:

```bash
dotnet test
```

To run only the tests that don't need Docker:

```bash
dotnet test --filter "FullyQualifiedName!~IntegrationTests&FullyQualifiedName!~FunctionalTests"
```

### Running the app with Docker

The Dockerfile builds the client and the API into one image, and the API serves the client from `wwwroot`. Docker
Compose runs that image alongside PostgreSQL, with the data kept in the `conveyancing-db` volume. From the solution
folder:

```bash
docker compose up --build
```

Then open <http://localhost:8080>.