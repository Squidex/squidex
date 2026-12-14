// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Text;

namespace Squidex.Domain.Apps.Core;

public static class PartitionKey
{
    public const string Wildcard = "*";
    private const char PartSeparator = ';';
    private const char ValueSeparator = '=';

    // The language is written first without a name, the other dimensions are sorted by name, wildcards are omitted.
    public static string Format(string? language, IEnumerable<KeyValuePair<string, string>> dimensions)
    {
        var sb = new StringBuilder();

        if (!string.IsNullOrEmpty(language))
        {
            sb.Append(language);
        }

        foreach (var (name, value) in dimensions.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (sb.Length > 0)
            {
                sb.Append(PartSeparator);
            }

            sb.Append(name);
            sb.Append(ValueSeparator);
            sb.Append(value);
        }

        if (sb.Length == 0)
        {
            return Wildcard;
        }

        return sb.ToString();
    }

    public static bool TryParse(string? key, out string? language, out Dictionary<string, string> dimensions)
    {
        language = null;
        dimensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        if (key == Wildcard)
        {
            return true;
        }

        var parts = key.Split(PartSeparator);

        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];

            if (part.Length == 0)
            {
                return false;
            }

            var separator = part.IndexOf(ValueSeparator, StringComparison.Ordinal);
            if (separator < 0)
            {
                // Only the first part can be the language.
                if (i > 0)
                {
                    return false;
                }

                language = part;
                continue;
            }

            var name = part[..separator];
            var value = part[(separator + 1)..];

            if (name.Length == 0 || value.Length == 0 || !dimensions.TryAdd(name, value))
            {
                return false;
            }
        }

        return true;
    }

    public static string GetLanguage(string key)
    {
        var separator = key.IndexOf(PartSeparator, StringComparison.Ordinal);

        var first = separator < 0 ? key : key[..separator];

        if (first == Wildcard || first.Contains(ValueSeparator, StringComparison.Ordinal))
        {
            return InvariantPartitioning.Key;
        }

        return first;
    }
}
