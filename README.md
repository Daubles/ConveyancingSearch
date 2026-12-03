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

- [Docker](https://www.docker.com/) (only if you want to run the app in a container)

### Running the app from Rider or Visual Studio

Open `ConveyancingSearch.slnx` and run both projects together: the API with its `https` profile, and the client
project, which runs `npm run dev`.

Then open <http://localhost:8080>.

## Runnng the app with Docker

The Dockerfile builds the client and the API into one image, and the API serves the client from `wwwroot`. Build
from the solution folder so both projects are in the build context:

```bash
docker build -f ConveyancingSearch.Api/Dockerfile -t conveyancing-search .
```

```bash
docker run --rm -p 8080:8080 conveyancing-search
```

Then open <http://localhost:8080>.