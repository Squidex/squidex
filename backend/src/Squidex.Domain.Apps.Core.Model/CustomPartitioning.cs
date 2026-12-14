// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;

namespace Squidex.Domain.Apps.Core;

public sealed class CustomPartitioning(string key, AppPartition partition, LanguagesConfig languages) : IFieldPartitioning
{
    public string Key => key;

    private static readonly string[] WildcardKeys = [PartitionKey.Wildcard];

    public AppPartition Partition => partition;

    public LanguagesConfig Languages => languages;

    // Without a language dimension, the field behaves like an invariant field with the wildcard as base value.
    public bool HasLanguage { get; } = partition.Dimensions.Any(x => x.IsLanguage);

    public string Master
    {
        get => HasLanguage ? languages.Master : PartitionKey.Wildcard;
    }

    // The base values are the languages or the wildcard. All other keys are partitions for specific dimension values.
    public IEnumerable<string> AllKeys
    {
        get => HasLanguage ? languages.AllKeys : WildcardKeys;
    }

    public IEnumerable<string> GetPriorities(string key)
    {
        return HasLanguage ? languages.GetPriorities(key) : [key];
    }

    public bool IsMaster(string key)
    {
        return HasLanguage ? languages.IsMaster(key) : key == PartitionKey.Wildcard;
    }

    public bool IsOptional(string key)
    {
        if (!HasLanguage)
        {
            return key != PartitionKey.Wildcard;
        }

        return !languages.Contains(key) || languages.IsOptional(key);
    }

    public bool Contains(string key)
    {
        if (!PartitionKey.TryParse(key, out var language, out var dimensions))
        {
            return false;
        }

        if (language != null && (!HasLanguage || !languages.Contains(language)))
        {
            return false;
        }

        var canonical = new List<KeyValuePair<string, string>>(dimensions.Count);

        foreach (var (dimensionKey, value) in dimensions)
        {
            var dimension = FindDimension(dimensionKey);

            if (dimension == null || !dimension.HasValue(value))
            {
                return false;
            }

            canonical.Add(new KeyValuePair<string, string>(dimension.Key, value));
        }

        // Only the canonical form is accepted, so that each combination has exactly one key.
        return string.Equals(PartitionKey.Format(language, canonical), key, StringComparison.Ordinal);
    }

    public string? GetName(string key)
    {
        if (HasLanguage && languages.Contains(key))
        {
            return languages.GetName(key);
        }

        return Contains(key) ? key : null;
    }

    public IReadOnlyList<string> GetCandidates(string? language, IReadOnlyDictionary<string, string>? coordinate)
    {
        // Each dimension contributes its concrete value first, then its fallbacks and the wildcard last.
        // The fallbacks of the language are handled later, when the languages are resolved.
        // The first dimension has the highest priority, therefore the combinations are ordered lexicographically.
        var options = new List<(string Key, bool IsLanguage, string?[] Values)>();

        foreach (var dimension in partition.Dimensions)
        {
            var values = new List<string?>();

            if (dimension.IsLanguage)
            {
                if (language != null)
                {
                    values.Add(language);
                }
            }
            else if (coordinate?.TryGetValue(dimension.Key, out var coordinateValue) == true)
            {
                values.AddRange(dimension.GetPriorities(coordinateValue));
            }

            values.Add(null);

            options.Add((dimension.Key, dimension.IsLanguage, values.ToArray()));
        }

        var result = new List<string>();

        void Collect(int index, string? currentLanguage, List<KeyValuePair<string, string>> currentDimensions)
        {
            if (index == options.Count)
            {
                result.Add(PartitionKey.Format(currentLanguage, currentDimensions));
                return;
            }

            var (key, isLanguage, values) = options[index];

            foreach (var value in values)
            {
                if (value == null)
                {
                    Collect(index + 1, currentLanguage, currentDimensions);
                }
                else if (isLanguage)
                {
                    Collect(index + 1, value, currentDimensions);
                }
                else
                {
                    currentDimensions.Add(new KeyValuePair<string, string>(key, value));

                    Collect(index + 1, currentLanguage, currentDimensions);

                    currentDimensions.RemoveAt(currentDimensions.Count - 1);
                }
            }
        }

        Collect(0, null, []);

        return result;
    }

    private AppPartitionDimension? FindDimension(string key)
    {
        return partition.Dimensions.FirstOrDefault(x => !x.IsLanguage && string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    public override string ToString()
    {
        return key;
    }
}
