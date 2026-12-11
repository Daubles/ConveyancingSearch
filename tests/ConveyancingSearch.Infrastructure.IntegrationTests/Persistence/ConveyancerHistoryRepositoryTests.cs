using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Application.Exceptions;
using ConveyancingSearch.Domain.History;
using ConveyancingSearch.Domain.Locations;
using ConveyancingSearch.Infrastructure.IntegrationTests.Fixtures;
using ConveyancingSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ConveyancingSearch.Infrastructure.IntegrationTests.Persistence;

[Collection(PostgresCollection.Name)]
public class ConveyancerHistoryRepositoryTests(PostgresFixture database)
{
    private static readonly DateOnly Week1 = new(2026, 11, 23);
    private static readonly DateOnly Week2 = Week1.AddDays(7);
    private static readonly DateOnly Week3 = Week2.AddDays(7);

    // Every test uses its own provider name so the tests don't see each other's data in the shared database.
    private readonly string _provider = $"provider-{Guid.NewGuid():N}";

    private readonly ConveyancerHistoryRepository _repository = new(database.DbContextFactory);

    private SearchSnapshot Snapshot(DateOnly week, City city = City.Leeds, LondonNeighbourhood? neighbourhood = null,
        params string[] keys) => new()
    {
        Provider = _provider,
        City = city,
        Neighbourhood = neighbourhood,
        WeekStart = week,
        CapturedAt = new DateTimeOffset(week.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
        Entries = keys.Select(k => new SnapshotEntry { ConveyancerKey = k, Name = $"Firm {k}" }).ToList()
    };

    [Fact]
    public async Task TryAddSnapshot_SavesTheSnapshotAndItsEntries()
    {
        var snapshot = Snapshot(Week1, keys: ["a", "b"]);
        snapshot.Entries[0] = new SnapshotEntry
        {
            ConveyancerKey = "a", Name = "Firm a", Address = "1 High St", PhoneNumber = "0123", Rating = 8,
            ReviewCount = 40
        };

        var added = await _repository.TryAddSnapshotAsync(snapshot, CancellationToken.None);

        added.ShouldBeTrue();
        await using var db = await database.DbContextFactory.CreateDbContextAsync();
        var saved = await db.SearchSnapshots.Include(s => s.Entries).SingleAsync(s => s.Provider == _provider);
        saved.City.ShouldBe(City.Leeds);
        saved.WeekStart.ShouldBe(Week1);
        saved.Entries.Count.ShouldBe(2);
        var entry = saved.Entries.Single(e => e.ConveyancerKey == "a");
        entry.Address.ShouldBe("1 High St");
        entry.PhoneNumber.ShouldBe("0123");
        entry.Rating.ShouldBe(8);
        entry.ReviewCount.ShouldBe(40);
    }

    [Fact]
    public async Task TryAddSnapshot_ForAWeekAlreadyStored_ReturnsFalse()
    {
        await _repository.TryAddSnapshotAsync(Snapshot(Week1, keys: "a"), CancellationToken.None);

        var added = await _repository.TryAddSnapshotAsync(Snapshot(Week1, keys: "b"), CancellationToken.None);

        added.ShouldBeFalse();
    }

    [Fact]
    public async Task TryAddSnapshot_ForAWeekAlreadyStoredWithANeighbourhood_ReturnsFalse()
    {
        await _repository.TryAddSnapshotAsync(
            Snapshot(Week1, City.London, LondonNeighbourhood.Soho, "a"), CancellationToken.None);

        var added = await _repository.TryAddSnapshotAsync(
            Snapshot(Week1, City.London, LondonNeighbourhood.Soho, "b"), CancellationToken.None);

        added.ShouldBeFalse();
    }

    [Fact]
    public async Task TryAddSnapshot_TreatsMissingNeighbourhoodsAsTheSameLocation()
    {
        // Nulls are normally distinct in a unique index; this one is configured so they aren't.
        await _repository.TryAddSnapshotAsync(Snapshot(Week1, City.Leeds, null, "a"), CancellationToken.None);

        var added = await _repository.TryAddSnapshotAsync(Snapshot(Week1, City.Leeds, null, "b"),
            CancellationToken.None);

        added.ShouldBeFalse();
    }

    [Fact]
    public async Task TryAddSnapshot_ForADifferentWeekOrLocation_Succeeds()
    {
        await _repository.TryAddSnapshotAsync(Snapshot(Week1, keys: "a"), CancellationToken.None);

        (await _repository.TryAddSnapshotAsync(Snapshot(Week2, keys: "a"), CancellationToken.None)).ShouldBeTrue();
        (await _repository.TryAddSnapshotAsync(Snapshot(Week1, City.Bristol, keys: "a"), CancellationToken.None))
            .ShouldBeTrue();
        (await _repository.TryAddSnapshotAsync(Snapshot(Week1, City.London, LondonNeighbourhood.Soho, "a"),
            CancellationToken.None)).ShouldBeTrue();
    }

    [Fact]
    public async Task GetLocationHistory_ReturnsTheFirstAndLastWeekEachBranchWasSeen()
    {
        await _repository.TryAddSnapshotAsync(Snapshot(Week1, keys: ["a", "b"]), CancellationToken.None);
        await _repository.TryAddSnapshotAsync(Snapshot(Week2, keys: ["a"]), CancellationToken.None);
        await _repository.TryAddSnapshotAsync(Snapshot(Week3, keys: ["a", "c"]), CancellationToken.None);

        var history = await _repository.GetLocationHistoryAsync(_provider, City.Leeds, null, CancellationToken.None);

        history.OrderBy(h => h.ConveyancerKey).ShouldBe([
            new ConveyancerWeeks("a", Week1, Week3),
            new ConveyancerWeeks("b", Week1, Week1),
            new ConveyancerWeeks("c", Week3, Week3)
        ]);
    }

    [Fact]
    public async Task GetLocationHistory_OnlyIncludesTheGivenProviderAndLocation()
    {
        await _repository.TryAddSnapshotAsync(Snapshot(Week1, City.Leeds, keys: "leeds"), CancellationToken.None);
        await _repository.TryAddSnapshotAsync(Snapshot(Week1, City.London, LondonNeighbourhood.Soho, "soho"),
            CancellationToken.None);
        await _repository.TryAddSnapshotAsync(Snapshot(Week1, City.London, LondonNeighbourhood.Camden, "camden"),
            CancellationToken.None);
        await _repository.TryAddSnapshotAsync(new SearchSnapshot
        {
            Provider = $"{_provider}-other",
            City = City.Leeds,
            WeekStart = Week1,
            Entries = [new SnapshotEntry { ConveyancerKey = "other", Name = "Other firm" }]
        }, CancellationToken.None);

        var leeds = await _repository.GetLocationHistoryAsync(_provider, City.Leeds, null, CancellationToken.None);
        var soho = await _repository.GetLocationHistoryAsync(_provider, City.London, LondonNeighbourhood.Soho,
            CancellationToken.None);

        leeds.ShouldHaveSingleItem().ConveyancerKey.ShouldBe("leeds");
        soho.ShouldHaveSingleItem().ConveyancerKey.ShouldBe("soho");
    }

    [Fact]
    public async Task GetLocationHistory_ForALocationWithNoSnapshots_IsEmpty()
    {
        var history = await _repository.GetLocationHistoryAsync(_provider, City.Bristol, null, CancellationToken.None);

        history.ShouldBeEmpty();
    }

    [Fact]
    public async Task WhenTheDatabaseIsUnreachable_ThrowsHistoryUnavailable()
    {
        var unreachable = new ConveyancerHistoryRepository(PostgresFixture.CreateFactory(
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2"));

        await Should.ThrowAsync<HistoryUnavailableException>(() =>
            unreachable.GetLocationHistoryAsync(_provider, City.Leeds, null, CancellationToken.None));
        await Should.ThrowAsync<HistoryUnavailableException>(() =>
            unreachable.TryAddSnapshotAsync(Snapshot(Week1, keys: "a"), CancellationToken.None));
    }
}
