using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace ConveyancingSearch.Api.FunctionalTests.Infrastructure;

/// <summary>
/// Runs the whole API in memory against a PostgreSQL container, with the scraper replaced by
/// <see cref="FakeConveyancerProvider"/>. The app applies its migrations on startup, as it does in production.
/// </summary>
public sealed class ConveyancingSearchApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17")
        .Build();

    public async Task InitializeAsync() => await _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Production, so requests go through the same pipeline as when deployed (e.g. the exception handler, and
        // binding failures reaching ValidationFilter rather than the developer exception page).
        builder.UseEnvironment(Environments.Production);

        builder.UseSetting($"ConnectionStrings:{ConveyancingSearchDbContext.ConnectionStringName}",
            _database.GetConnectionString());

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IConveyancerProvider>();
            services.AddSingleton<IConveyancerProvider, FakeConveyancerProvider>();
        });
    }

    public async Task<ConveyancingSearchDbContext> CreateDbContextAsync() =>
        await Services.GetRequiredService<IDbContextFactory<ConveyancingSearchDbContext>>().CreateDbContextAsync();
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ConveyancingSearchApiFactory>
{
    public const string Name = "Api";
}
