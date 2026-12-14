// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Text;
using Squidex.Infrastructure.Collections;

namespace Squidex.Domain.Apps.Core;

public readonly record struct PartitionKey
{
    private const char PartSeparator = ';';
    private const char ValueSeparator = '=';
    private const string WildcardText = "*";

    // The default value has no dimensions and is therefore the wildcard.
    public static readonly PartitionKey Wildcard;

    private readonly ReadonlyList<KeyValuePair<string, string>>? dimensions;
    private readonly string? text;

    public IReadOnlyList<KeyValuePair<string, string>> Dimensions
    {
        get => dimensions ?? ReadonlyList.Empty<KeyValuePair<string, string>>();
    }

    public bool IsWildcard
    {
        get => dimensions == null;
    }

    public PartitionKey(IEnumerable<KeyValuePair<string, string>> dimensions)
    {
        // The dimensions are sorted by name and wildcards are omitted, so that each combination has exactly one key.
        var sorted =
            dimensions
                .Where(x => !string.IsNullOrEmpty(x.Value))
                .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                .ToReadonlyList();

        if (sorted.Count == 0)
        {
            this.dimensions = null;
            text = null;
            return;
        }

        this.dimensions = sorted;
        text = Format(sorted);
    }

    public static bool TryParse(string? value, out PartitionKey result)
    {
        result = Wildcard;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (value == WildcardText)
        {
            return true;
        }

        var parsed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var part in value.Split(PartSeparator))
        {
            var separator = part.IndexOf(ValueSeparator, StringComparison.Ordinal);
            if (separator <= 0)
            {
                return false;
            }

            var name = part[..separator];
            var dimensionValue = part[(separator + 1)..];

            if (dimensionValue.Length == 0 || !parsed.TryAdd(name, dimensionValue))
            {
                return false;
            }
        }

        result = new PartitionKey(parsed);
        return true;
    }

    public override string ToString()
    {
        return text ?? WildcardText;
    }

    private static string Format(IEnumerable<KeyValuePair<string, string>> dimensions)
    {
        var sb = new StringBuilder();

        foreach (var (name, value) in dimensions)
        {
            if (sb.Length > 0)
            {
                sb.Append(PartSeparator);
            }

            sb.Append(name);
            sb.Append(ValueSeparator);
            sb.Append(value);
        }

        return sb.ToString();
    }
}
