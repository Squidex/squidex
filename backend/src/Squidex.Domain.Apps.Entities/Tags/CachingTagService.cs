// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Options;
using Squidex.Caching;
using Squidex.Domain.Apps.Core.Tags;
using Squidex.Infrastructure;

namespace Squidex.Domain.Apps.Entities.Tags;

public sealed class CachingTagService(ITagService inner, IReplicatedCache tagCache, IOptions<TagCacheOptions> options) : ITagService
{
    private readonly TagCacheOptions options = options.Value;

    public async Task<Dictionary<string, string>> GetTagNamesAsync(DomainId id, string group, HashSet<string> ids,
        CancellationToken ct = default)
    {
        Guard.NotNull(ids);

        if (options.CacheDuration <= TimeSpan.Zero)
        {
            return await inner.GetTagNamesAsync(id, group, ids, ct);
        }

        var cacheKey = GetNamesKey(id, group);

        if (tagCache.TryGetValue(cacheKey, out var cached) && cached is TagsExport cachedExport)
        {
            var cachedNames = GetNames(cachedExport, ids);

            // Tag IDs are random, therefore an unknown ID means that the tag has been created after the cache entry.
            if (cachedNames.Count == ids.Count)
            {
                return cachedNames;
            }
        }

        var export = await inner.GetExportableTagsAsync(id, group, ct);

        await tagCache.AddAsync(
            [new KeyValuePair<string, object?>(cacheKey, export)],
            options.CacheDuration,
            default);
        return GetNames(export, ids);
    }

    public async Task<TagsSet> GetTagsAsync(DomainId id, string group,
        CancellationToken ct = default)
    {
        if (options.CacheDuration <= TimeSpan.Zero)
        {
            return await inner.GetTagsAsync(id, group, ct);
        }

        var cacheKey = GetTagsKey(id, group);

        if (tagCache.TryGetValue(cacheKey, out var cached) && cached is TagsSet cachedTags)
        {
            return cachedTags;
        }

        var tags = await inner.GetTagsAsync(id, group, ct);

        await tagCache.AddAsync(
            [new KeyValuePair<string, object?>(cacheKey, tags)],
            options.CacheDuration,
            default);
        return tags;
    }

    public Task<TagsExport> GetExportableTagsAsync(DomainId id, string group,
        CancellationToken ct = default)
    {
        // Used for backups and must always be up to date.
        return inner.GetExportableTagsAsync(id, group, ct);
    }

    public async Task<Dictionary<string, string>> GetTagIdsAsync(DomainId id, string group, HashSet<string> names,
        CancellationToken ct = default)
    {
        var result = await inner.GetTagIdsAsync(id, group, names, ct);

        // New tags might have been created.
        await InvalidateAsync(id, group);

        return result;
    }

    public async Task UpdateAsync(DomainId id, string group, Dictionary<string, int> updates,
        CancellationToken ct = default)
    {
        await inner.UpdateAsync(id, group, updates, ct);
        await InvalidateAsync(id, group);
    }

    public async Task RenameTagAsync(DomainId id, string group, string name, string newName,
        CancellationToken ct = default)
    {
        await inner.RenameTagAsync(id, group, name, newName, ct);
        await InvalidateAsync(id, group);
    }

    public async Task RebuildTagsAsync(DomainId id, string group, TagsExport export,
        CancellationToken ct = default)
    {
        await inner.RebuildTagsAsync(id, group, export, ct);
        await InvalidateAsync(id, group);
    }

    public async Task ClearAsync(DomainId id, string group,
        CancellationToken ct = default)
    {
        await inner.ClearAsync(id, group, ct);
        await InvalidateAsync(id, group);
    }

    public Task ClearAsync(
        CancellationToken ct = default)
    {
        // Only resets the counts before they are recalculated, which invalidates the cache entries again.
        return inner.ClearAsync(ct);
    }

    private Task InvalidateAsync(DomainId id, string group)
    {
        if (options.CacheDuration <= TimeSpan.Zero)
        {
            return Task.CompletedTask;
        }

        // The change has already been written, therefore the cache is invalidated without cancellation.
        return tagCache.RemoveAsync([GetNamesKey(id, group), GetTagsKey(id, group)]);
    }

    private static Dictionary<string, string> GetNames(TagsExport export, HashSet<string> ids)
    {
        var result = new Dictionary<string, string>();

        foreach (var id in ids)
        {
            if (export.Tags.TryGetValue(id, out var tag))
            {
                result[id] = tag.Name;
            }
        }

        return result;
    }

    private static string GetNamesKey(DomainId id, string group)
    {
        return $"{typeof(CachingTagService)}_Names_{id}_{group}";
    }

    private static string GetTagsKey(DomainId id, string group)
    {
        return $"{typeof(CachingTagService)}_Tags_{id}_{group}";
    }
}
