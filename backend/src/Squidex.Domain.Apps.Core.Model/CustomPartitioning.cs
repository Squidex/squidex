// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Diagnostics.CodeAnalysis;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Domain.Apps.Core;

public sealed class CustomPartitioning : IFieldPartitioning
{
    public const string ValuesName = "partitions";

    private const int MaxStackRanks = 32;

    private static readonly string[] WildcardKeys = [PartitionKey.Wildcard.ToString()];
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

        foreach (var (dimensionKey, value) in partitionKey)
        {
            // The key must have the same casing as the dimension, so that each combination has exactly one key.
            var index = IndexOf(dimensionKey, StringComparison.Ordinal);
            if (index < 0 || !TryGetPriorities(index, value, out _))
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

    public string? FindKey(PartitionKey requested, ContentFieldData source)
    {
        var count = dimensionsResolved.Length;

        // The method is called for each field of each content, therefore we avoid allocations.
        var ranks = count <= MaxStackRanks ? stackalloc int[count] : new int[count];

        var resultKey = (string?)null;
        var resultRanks = count <= MaxStackRanks ? stackalloc int[count] : new int[count];

        // Only the existing keys are compared, because the number of possible combinations grows exponentially.
        foreach (var (candidateKey, candidateValue) in source)
        {
            if (candidateValue == JsonValue.Null || !TryGetRanks(candidateKey, requested, ranks))
            {
                continue;
            }

            // The first dimension has the highest priority, therefore the ranks are compared lexicographically.
            if (resultKey == null || ranks.SequenceCompareTo(resultRanks) < 0)
            {
                resultKey = candidateKey;
                ranks.CopyTo(resultRanks);
            }
        }

        return resultKey;
    }

    private bool TryGetRanks(string candidateKey, PartitionKey requested, Span<int> ranks)
    {
        if (!PartitionKey.TryParse(candidateKey, out var partitionKey))
        {
            return false;
        }

        // The requested value comes first, then its fallbacks and the wildcard last, where the dimension is omitted.
        ranks.Fill(int.MaxValue);

        foreach (var (dimensionKey, value) in partitionKey)
        {
            var index = IndexOf(dimensionKey, StringComparison.Ordinal);
            if (index < 0)
            {
                return false;
            }

            var rank = GetRank(index, value, requested);
            if (rank < 0)
            {
                return false;
            }

            ranks[index] = rank;
        }

        return true;
    }

    private int GetRank(int index, ReadOnlySpan<char> value, PartitionKey requested)
    {
        // Unknown dimensions and values are ignored, because the request is the same for all fields.
        foreach (var (requestedKey, requestedValue) in requested)
        {
            if (!requestedKey.Equals(dimensionsResolved[index].Key, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TryGetPriorities(index, requestedValue, out var priorities))
            {
                return -1;
            }

            for (var i = 0; i < priorities.Length; i++)
            {
                if (value.SequenceEqual(priorities[i]))
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private bool TryGetPriorities(int index, ReadOnlySpan<char> value, [MaybeNullWhen(false)] out string[] priorities)
    {
        return dimensionsPriorities[index].GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(value, out priorities);
    }

    private int IndexOf(ReadOnlySpan<char> dimensionKey, StringComparison comparison)
    {
        for (var i = 0; i < dimensionsResolved.Length; i++)
        {
            if (dimensionKey.Equals(dimensionsResolved[i].Key, comparison))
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
