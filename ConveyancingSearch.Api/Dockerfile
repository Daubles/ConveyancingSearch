FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["ConveyancingSearch.Api/ConveyancingSearch.Api.csproj", "ConveyancingSearch.Api/"]
RUN dotnet restore "ConveyancingSearch.Api/ConveyancingSearch.Api.csproj"
COPY . .
WORKDIR "/src/ConveyancingSearch.Api"
RUN dotnet build "./ConveyancingSearch.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./ConveyancingSearch.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ConveyancingSearch.Api.dll"]
