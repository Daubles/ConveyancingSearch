using ConveyancingSearch.Infrastructure.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace ConveyancingSearch.Infrastructure.IntegrationTests.Persistence;

[Collection(PostgresCollection.Name)]
public class MigrationTests(PostgresFixture database)
{
    [Fact]
    public async Task AllMigrationsAreApplied()
    {
        await using var db = await database.DbContextFactory.CreateDbContextAsync();

        (await db.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task TheModelHasNoChangesMissingAMigration()
    {
        await using var db = await database.DbContextFactory.CreateDbContextAsync();

        db.Database.HasPendingModelChanges().ShouldBeFalse(
            "The EF model has changed since the last migration; add one with 'dotnet ef migrations add'.");
    }
}
