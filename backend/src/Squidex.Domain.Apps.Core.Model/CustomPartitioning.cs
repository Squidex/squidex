// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure.Collections;

namespace Squidex.Domain.Apps.Core;

public sealed class CustomPartitioning(string key, AppPartition partition, LanguagesConfig languages) : IFieldPartitioning
{
    private static readonly string[] WildcardKeys = [PartitionKey.Wildcard.ToString()];

    public string Key => key;

    public AppPartition Partition => partition;

    // The language dimension is a normal dimension, but its values and fallbacks are taken from the languages of the app.
    public IReadOnlyList<AppPartitionDimension> Dimensions { get; } =
        partition.Dimensions.Select(x => x.IsLanguage ? WithLanguages(x, languages) : x).ToList();

    public string Master => PartitionKey.Wildcard.ToString();

    // The wildcard is the base value. All other keys are partitions for specific dimension values.
    public IEnumerable<string> AllKeys => WildcardKeys;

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
        return key != PartitionKey.Wildcard.ToString();
    }

    public bool Contains(string key)
    {
        if (!PartitionKey.TryParse(key, out var partitionKey))
        {
            return false;
        }

        var canonical = new List<KeyValuePair<string, string>>(partitionKey.Dimensions.Count);

        foreach (var (dimensionKey, value) in partitionKey.Dimensions)
        {
            var dimension = FindDimension(dimensionKey);

            if (dimension == null || !dimension.HasValue(value))
            {
                return false;
            }

            canonical.Add(new KeyValuePair<string, string>(dimension.Key, value));
        }

        // Only the canonical form is accepted, so that each combination has exactly one key.
        return string.Equals(new PartitionKey(canonical).ToString(), key, StringComparison.Ordinal);
    }

    public string? GetName(string key)
    {
        return Contains(key) ? key : null;
    }

    public IReadOnlyList<PartitionKey> GetCandidates(IReadOnlyDictionary<string, string>? coordinate)
    {
        // Each dimension contributes its concrete value first, then its fallbacks and the wildcard last.
        // The first dimension has the highest priority, therefore the combinations are ordered lexicographically.
        var options = new List<(string Key, string?[] Values)>();

        foreach (var dimension in Dimensions)
        {
            var values = new List<string?>();

            if (coordinate?.TryGetValue(dimension.Key, out var coordinateValue) == true)
            {
                values.AddRange(dimension.GetPriorities(coordinateValue));
            }

            values.Add(null);

            options.Add((dimension.Key, values.ToArray()));
        }

        var result = new List<PartitionKey>();

        void Collect(int index, List<KeyValuePair<string, string>> currentDimensions)
        {
            if (index == options.Count)
            {
                result.Add(new PartitionKey(currentDimensions));
                return;
            }

            var (key, values) = options[index];

            foreach (var value in values)
            {
                if (value == null)
                {
                    Collect(index + 1, currentDimensions);
                    continue;
                }

                currentDimensions.Add(new KeyValuePair<string, string>(key, value));

                Collect(index + 1, currentDimensions);

                currentDimensions.RemoveAt(currentDimensions.Count - 1);
            }
        }

        Collect(0, []);

        return result;
    }

    private AppPartitionDimension? FindDimension(string key)
    {
        return Dimensions.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    private static AppPartitionDimension WithLanguages(AppPartitionDimension dimension, LanguagesConfig languages)
    {
        var values =
            languages.Values.Select(x =>
                new AppPartitionValue(
                    x.Key,
                    languages.GetName(x.Key),
                    x.Value.Fallbacks.Select(f => f.Iso2Code).ToReadonlyList(),
                    languages.IsMaster(x.Key)))
                .ToReadonlyList();

        return new AppPartitionDimension(dimension.Key, dimension.Name, true, values);
    }

    public override string ToString()
    {
        return key;
    }
}
