# Conveyancing Search

Search for conveyancing solicitors by city

The solution has two projects:

| Project | What it is |
|---|---|
| `ConveyancingSearch.Api` | ASP.NET Core minimal API (.NET 10).
| `ConveyancingSearch.Client` | React + TypeScript app built with Vite. Talks to the API through `/api`.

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