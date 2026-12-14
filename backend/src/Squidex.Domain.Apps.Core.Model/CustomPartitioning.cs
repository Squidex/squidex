// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Collections.Concurrent;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure.Collections;

namespace Squidex.Domain.Apps.Core;

public sealed class CustomPartitioning : IFieldPartitioning
{
    private const int MaxCachedCandidates = 100;
    private static readonly string[] WildcardKeys = [PartitionKey.Wildcard.ToString()];
    private readonly ConcurrentDictionary<PartitionKey, PartitionKey[]> candidates = new ConcurrentDictionary<PartitionKey, PartitionKey[]>();
    private readonly Dictionary<string, string[]>[] dimensionsPriorities;
    private readonly AppPartitionDimension[] dimensionsResolved;
    private readonly string key;

    public string Key => key;

    public string Master => PartitionKey.Wildcard.ToString();

    public IReadOnlyList<AppPartitionDimension> Dimensions => dimensionsResolved;

    public IEnumerable<string> AllKeys => WildcardKeys;

    public CustomPartitioning(string key, AppPartition partition, LanguagesConfig languages)
    {
        this.key = key;

        dimensionsResolved = new AppPartitionDimension[partition.Dimensions.Count];
        dimensionsPriorities = new Dictionary<string, string[]>[partition.Dimensions.Count];

        for (var i = 0; i < dimensionsResolved.Length; i++)
        {
            var dimension = partition.Dimensions[i];

            if (dimension.IsLanguage)
            {
                dimension = WithLanguages(dimension, languages);
            }

            // The priorities are needed for every request, therefore we only compute them once.
            var priorities = new Dictionary<string, string[]>(dimension.Values.Count, StringComparer.Ordinal);

            foreach (var value in dimension.Values)
            {
                priorities[value.Key] = dimension.GetPriorities(value.Key).ToArray();
            }

            dimensionsResolved[i] = dimension;
            dimensionsPriorities[i] = priorities;
        }
    }

    public IEnumerable<string> GetPriorities(string key)
    {
        return [key];
    }

    public bool IsMaster(string key)
    {
        return key == PartitionKey.Wildcard.ToString();
    }

    public bool IsOptional(string key)
    {
        // Only the wildcard is required, all other keys are partitions for specific dimension values.
        return key != PartitionKey.Wildcard.ToString();
    }

    public bool Contains(string key)
    {
        if (!PartitionKey.TryParse(key, out var partitionKey))
        {
            return false;
        }

        // Only the canonical form is accepted, so that each combination has exactly one key.
        if (!string.Equals(partitionKey.ToString(), key, StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var (dimensionKey, value) in partitionKey.Dimensions)
        {
            // The key must have the same casing as the dimension, so that each combination has exactly one key.
            var index = IndexOf(dimensionKey, StringComparison.Ordinal);

            if (index < 0 || !dimensionsPriorities[index].ContainsKey(value))
            {
                return false;
            }
        }

        return true;
    }

    public string? GetName(string key)
    {
        return Contains(key) ? key : null;
    }

    public IReadOnlyList<PartitionKey> GetCandidates(PartitionKey requested)
    {
        if (candidates.TryGetValue(requested, out var cached))
        {
            return cached;
        }

        var options = new string[]?[dimensionsResolved.Length];

        foreach (var (dimensionKey, value) in requested.Dimensions)
        {
            // Unknown dimensions and values are ignored, because the request is the same for all fields.
            var index = IndexOf(dimensionKey, StringComparison.OrdinalIgnoreCase);

            if (index >= 0 && dimensionsPriorities[index].TryGetValue(value, out var values))
            {
                options[index] = values;
            }
        }

        var result = BuildCandidates(options);

        // The requested keys come from the clients, therefore the cache is limited.
        if (candidates.Count < MaxCachedCandidates)
        {
            candidates.TryAdd(requested, result);
        }

        return result;
    }

    private PartitionKey[] BuildCandidates(string[]?[] options)
    {
        // Each dimension contributes its requested value first, then its fallbacks and the wildcard last.
        // The first dimension has the highest priority, therefore the combinations are ordered lexicographically.
        var total = 1;

        foreach (var values in options)
        {
            total *= (values?.Length ?? 0) + 1;
        }

        var result = new PartitionKey[total];

        var buffer = new KeyValuePair<string, string>[options.Length];
        var indexes = new int[options.Length];

        for (var candidate = 0; candidate < total; candidate++)
        {
            var count = 0;

            for (var i = 0; i < options.Length; i++)
            {
                var values = options[i];

                // The index after the last value is the wildcard, where the dimension is omitted.
                if (values != null && indexes[i] < values.Length)
                {
                    buffer[count++] = new KeyValuePair<string, string>(dimensionsResolved[i].Key, values[indexes[i]]);
                }
            }

            result[candidate] = PartitionKey.Create(buffer.AsSpan(0, count));

            // Increment the indexes like an odometer, starting with the dimension with the lowest priority.
            for (var i = options.Length - 1; i >= 0; i--)
            {
                if (++indexes[i] <= (options[i]?.Length ?? 0))
                {
                    break;
                }

                indexes[i] = 0;
            }
        }

        return result;
    }

    private int IndexOf(string dimensionKey, StringComparison comparison)
    {
        for (var i = 0; i < dimensionsResolved.Length; i++)
        {
            if (string.Equals(dimensionsResolved[i].Key, dimensionKey, comparison))
            {
                return i;
            }
        }

        return -1;
    }

    private static AppPartitionDimension WithLanguages(AppPartitionDimension dimension, LanguagesConfig languages)
    {
        // The language dimension is a normal dimension, but its values and fallbacks are taken from the languages of the app.
        var values = new List<AppPartitionValue>(languages.Values.Count);

        foreach (var (language, config) in languages.Values)
        {
            var fallbacks = new List<string>(config.Fallbacks.Count);

            foreach (var fallback in config.Fallbacks)
            {
                fallbacks.Add(fallback.Iso2Code);
            }

            values.Add(new AppPartitionValue(language, languages.GetName(language), new ReadonlyList<string>(fallbacks), languages.IsMaster(language)));
        }

        return new AppPartitionDimension(dimension.Key, dimension.Name, true, new ReadonlyList<AppPartitionValue>(values));
    }

    public override string ToString()
    {
        return key;
    }
}
