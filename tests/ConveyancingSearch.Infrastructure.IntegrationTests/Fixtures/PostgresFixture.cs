using ConveyancingSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Testcontainers.PostgreSql;

namespace ConveyancingSearch.Infrastructure.IntegrationTests.Fixtures;

/// <summary>A migrated PostgreSQL database in a container, shared by every test in the collection.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17")
        .Build();

    public IDbContextFactory<ConveyancingSearchDbContext> DbContextFactory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        DbContextFactory = CreateFactory(_container.GetConnectionString());

        await using var db = await DbContextFactory.CreateDbContextAsync();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public static IDbContextFactory<ConveyancingSearchDbContext> CreateFactory(string connectionString) =>
        new PooledDbContextFactory<ConveyancingSearchDbContext>(
            new DbContextOptionsBuilder<ConveyancingSearchDbContext>().UseNpgsql(connectionString).Options);
}

[CollectionDefinition(Name)]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
