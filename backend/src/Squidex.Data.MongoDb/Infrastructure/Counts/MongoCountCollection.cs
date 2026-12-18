// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using NodaTime;
using Squidex.Infrastructure.Tasks;

namespace Squidex.Infrastructure.Counts;

internal sealed class MongoCountCollection(IMongoDatabase database, ILogger log, string name) : MongoRepositoryBase<MongoCountEntity>(database)
{
    private const long CacheLimit = 5_000;
    private readonly ConcurrentDictionary<string, bool> pendingRefreshes = new ConcurrentDictionary<string, bool>();
    private readonly string collectionName = $"{name}_Count";

    protected override string CollectionName()
    {
        return collectionName;
    }

    public async Task<long> GetOrAddAsync(string key, Func<CancellationToken, Task<long>> provider,
        CancellationToken ct)
    {
        var (cachedTotal, isOutdated) = await CountAsync(key, ct);

        // This is our hardcoded limit at the moment. Usually schemas are much smaller anyway.
        if (cachedTotal < CacheLimit)
        {
            // We always want to have up to date collection sizes for smaller schemas.
            return await RefreshTotalAsync(key, cachedTotal, provider, ct);
        }

        if (isOutdated)
        {
            // If we have a lot of items, the query might be slow and therefore we execute it in the background.
            RefreshSilentAsync(key, cachedTotal, provider).Forget();
        }

        return cachedTotal;
    }

    private async Task RefreshSilentAsync(string key, long cachedCount, Func<CancellationToken, Task<long>> provider)
    {
        // Other requests for the same key would only run the same slow query again.
        if (!pendingRefreshes.TryAdd(key, true))
        {
            return;
        }

        try
        {
            await RefreshTotalAsync(key, cachedCount, provider, default);
        }
        catch (Exception ex)
        {
            LogMessages.LogFailedToUpdateCount(log, collectionName, ex);
        }
        finally
        {
            pendingRefreshes.TryRemove(key, out _);
        }
    }

    private async Task<long> RefreshTotalAsync(string key, long cachedCount, Func<CancellationToken, Task<long>> provider,
        CancellationToken ct)
    {
        var actualCount = await provider(ct);

        // Small totals are never served from the cache, but larger totals need the new timestamp to become fresh again.
        if (actualCount == cachedCount && actualCount < CacheLimit)
        {
            return actualCount;
        }

        var now = SystemClock.Instance.GetCurrentInstant();

        await Collection.UpdateOneAsync(x => x.Key == key,
            Update
                .SetOnInsert(x => x.Key, key)
                .Set(x => x.Count, actualCount)
                .Set(x => x.Created, now),
            Upsert, ct);

        return actualCount;
    }

    private async Task<(long, bool)> CountAsync(string key,
        CancellationToken ct)
    {
        var entity = await Collection.Find(x => x.Key == key).FirstOrDefaultAsync(ct);

        if (entity != null)
        {
            var now = SystemClock.Instance.GetCurrentInstant();

            return (entity.Count, now - entity.Created > Duration.FromSeconds(10));
        }

        return (0, true);
    }
}
