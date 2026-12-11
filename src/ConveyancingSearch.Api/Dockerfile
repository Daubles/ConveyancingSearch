FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

# -- React Client ---
FROM node:24-alpine AS client
WORKDIR /client
COPY ["src/ConveyancingSearch.Client/package.json", "src/ConveyancingSearch.Client/package-lock.json", "./"]
RUN npm ci
COPY src/ConveyancingSearch.Client/ .
RUN npm run build

# --- API ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/ConveyancingSearch.Api/ConveyancingSearch.Api.csproj", "ConveyancingSearch.Api/"]
COPY ["src/ConveyancingSearch.Application/ConveyancingSearch.Application.csproj", "ConveyancingSearch.Application/"]
COPY ["src/ConveyancingSearch.Domain/ConveyancingSearch.Domain.csproj", "ConveyancingSearch.Domain/"]
COPY ["src/ConveyancingSearch.Infrastructure/ConveyancingSearch.Infrastructure.csproj", "ConveyancingSearch.Infrastructure/"]
RUN dotnet restore "ConveyancingSearch.Api/ConveyancingSearch.Api.csproj"
COPY ["src/ConveyancingSearch.Api/", "ConveyancingSearch.Api/"]
COPY ["src/ConveyancingSearch.Application/", "ConveyancingSearch.Application/"]
COPY ["src/ConveyancingSearch.Domain/", "ConveyancingSearch.Domain/"]
COPY ["src/ConveyancingSearch.Infrastructure/", "ConveyancingSearch.Infrastructure/"]
WORKDIR "/src/ConveyancingSearch.Api"
RUN dotnet build "./ConveyancingSearch.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./ConveyancingSearch.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY --from=client /client/dist ./wwwroot
ENTRYPOINT ["dotnet", "ConveyancingSearch.Api.dll"]
