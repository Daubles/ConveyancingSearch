# Conveyancing Search

Search for conveyancing solicitors by city

The solution follows a clean architecture layout. Dependencies point inwards: Api → Infrastructure → Application → Domain.

| Project | What it is |
|---|---|
| `ConveyancingSearch.Domain` | Core types with no dependencies: locations, conveyancer listings, search queries and history snapshots.
| `ConveyancingSearch.Application` | Use cases (searching, recording history, flagging new conveyancers), DTOs, and the interfaces (`IConveyancerProvider`, `ISearchHistoryRepository`) that outer layers implement.
| `ConveyancingSearch.Infrastructure` | Implementations of those interfaces: the solicitors.com scraper, EF Core/PostgreSQL persistence and migrations, and caching.
| `ConveyancingSearch.Api` | ASP.NET Core minimal API (.NET 10). Composes the layers and exposes the HTTP endpoints.
| `ConveyancingSearch.Client` | React + TypeScript app built with Vite. Talks to the API through `/api`.

EF Core migrations live in the Infrastructure project. To add one:

```bash
dotnet ef migrations add <Name> --project ConveyancingSearch.Infrastructure --startup-project ConveyancingSearch.Api --output-dir Persistence/Migrations
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 24 or later (the version the Docker image builds with)
- A trusted HTTPS development certificate for the API:

  ```bash
  dotnet dev-certs https --trust
  ```

- [Docker](https://www.docker.com/), for the PostgreSQL database


### Running the app with Docker

The Dockerfile builds the client and the API into one image, and the API serves the client from `wwwroot`. Docker
Compose runs that image alongside PostgreSQL, with the data kept in the `conveyancing-db` volume. From the solution
folder:

```bash
docker compose up --build
```

Then open <http://localhost:8080>.