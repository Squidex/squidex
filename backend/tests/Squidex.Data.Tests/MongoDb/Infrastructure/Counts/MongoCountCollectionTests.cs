// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using NodaTime;
using Squidex.Infrastructure.Counts;
using Squidex.MongoDb.TestHelpers;

namespace Squidex.MongoDb.Infrastructure.Counts;

[Trait("Category", "TestContainer")]
[Collection(MongoFixtureCollection.Name)]
public class MongoCountCollectionTests : IAsyncLifetime
{
    private readonly string key = Guid.NewGuid().ToString();
    private readonly IMongoCollection<MongoCountEntity> collection;
    private readonly MongoCountCollection sut;
    private long countActual;
    private int countCalls;

    public MongoCountCollectionTests(MongoFixture fixture)
    {
        collection = fixture.Database.GetCollection<MongoCountEntity>("Tests_Count");

        sut = new MongoCountCollection(fixture.Database, A.Fake<ILogger>(), "Tests");
    }

    public async ValueTask InitializeAsync()
    {
        await sut.InitializeAsync(default);
    }

    public ValueTask DisposeAsync()
    {
        return default;
    }

    [Fact]
    public async Task Should_count_if_not_cached()
    {
        countActual = 6_000;

        Assert.Equal(6_000, await GetAsync());
        Assert.Equal(1, countCalls);
    }

    [Fact]
    public async Task Should_always_count_small_totals()
    {
        countActual = 100;

        Assert.Equal(100, await GetAsync());
        Assert.Equal(100, await GetAsync());
        Assert.Equal(2, countCalls);
    }

    [Fact]
    public async Task Should_not_count_large_totals_if_fresh()
    {
        countActual = 6_000;

        await GetAsync();
        await GetAsync();

        Assert.Equal(1, countCalls);
    }

    [Fact]
    public async Task Should_become_fresh_again_if_total_has_not_changed()
    {
        countActual = 6_000;

        var outdated = await CreateOutdatedAsync(6_000);

        Assert.Equal(6_000, await GetAsync());
        await WaitForUpdateAsync(outdated);

        await GetAsync();
        Assert.Equal(1, countCalls);
    }

    [Fact]
    public async Task Should_return_cached_total_and_update_in_background_if_outdated()
    {
        countActual = 7_000;

        var outdated = await CreateOutdatedAsync(6_000);

        Assert.Equal(6_000, await GetAsync());
        await WaitForUpdateAsync(outdated);

        Assert.Equal(7_000, await GetAsync());
        Assert.Equal(1, countCalls);
    }

    [Fact]
    public async Task Should_only_count_once_for_parallel_requests()
    {
        countActual = 6_000;

        var outdated = await CreateOutdatedAsync(6_000);
        var blocker = new TaskCompletionSource();

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(6_000, await GetAsync(blocker.Task));
        }

        blocker.SetResult();
        await WaitForUpdateAsync(outdated);

        Assert.Equal(1, countCalls);
    }

    [Fact]
    public async Task Should_count_again_if_previous_count_has_failed()
    {
        countActual = 6_000;

        var outdated = await CreateOutdatedAsync(6_000);

        await sut.GetOrAddAsync(key, _ => Task.FromException<long>(new InvalidOperationException()), default);
        await GetAsync();
        await WaitForUpdateAsync(outdated);

        Assert.Equal(1, countCalls);
    }

    private Task<long> GetAsync(Task? blocker = null)
    {
        return sut.GetOrAddAsync(key, async _ =>
        {
            Interlocked.Increment(ref countCalls);

            await (blocker ?? Task.CompletedTask);
            return countActual;
        }, default);
    }

    private async Task<Instant> CreateOutdatedAsync(long count)
    {
        var created = Instant.FromUtc(2020, 1, 1, 0, 0);

        await collection.InsertOneAsync(new MongoCountEntity { Key = key, Count = count, Created = created });
        return created;
    }

    private async Task WaitForUpdateAsync(Instant created)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        while ((await collection.Find(x => x.Key == key).SingleAsync(cts.Token)).Created == created)
        {
            await Task.Delay(20, cts.Token);
        }
    }
}
