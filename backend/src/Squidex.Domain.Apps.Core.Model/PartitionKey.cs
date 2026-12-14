// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Domain.Apps.Core;

public readonly record struct PartitionKey
{
    private const char PartSeparator = ';';
    private const char ValueSeparator = '=';
    private const string WildcardText = "*";

    public static readonly PartitionKey Wildcard;

    private readonly KeyValuePair<string, string>[]? dimensions;
    private readonly string? text;

    public ReadOnlySpan<KeyValuePair<string, string>> Dimensions
    {
        get => dimensions;
    }

    public bool IsWildcard
    {
        get
        {
            // The default value has no dimensions and is therefore the wildcard.
            return dimensions == null;
        }
    }

    private PartitionKey(KeyValuePair<string, string>[] dimensions, string text)
    {
        this.dimensions = dimensions;
        this.text = text;
    }

    public static PartitionKey CreateFromValues(IEnumerable<string> values)
    {
        var parsedDimensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Each value has the format "name=value". The last value of a dimension wins, invalid values are ignored.
        foreach (var value in values)
        {
            var separator = value.IndexOf(ValueSeparator, StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            parsedDimensions[value[..separator].Trim()] = value[(separator + 1)..].Trim();
        }

        return Create(parsedDimensions.ToArray());
    }

    public static PartitionKey Create(ReadOnlySpan<KeyValuePair<string, string>> source)
    {
        var count = 0;

        // Dimensions without a value or with the wildcard are not set and therefore omitted.
        foreach (var dimension in source)
        {
            if (!IsWildcardValue(dimension.Value))
            {
                count++;
            }
        }

        if (count == 0)
        {
            return Wildcard;
        }

        var result = new KeyValuePair<string, string>[count];
        var index = 0;

        foreach (var dimension in source)
        {
            if (!IsWildcardValue(dimension.Value))
            {
                result[index++] = dimension;
            }
        }

        Sort(result);

        return new PartitionKey(result, Format(result));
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

        var span = value.AsSpan();

        // Each part needs a name and a value, therefore keys without a separator (e.g. languages) are rejected early.
        if (!span.Contains(ValueSeparator))
        {
            return false;
        }

        var parsed = new KeyValuePair<string, string>[span.Count(PartSeparator) + 1];
        var index = 0;
        var isCanonical = true;

        foreach (var range in span.Split(PartSeparator))
        {
            var part = span[range];

            var separator = part.IndexOf(ValueSeparator);
            if (separator <= 0 || separator == part.Length - 1)
            {
                return false;
            }

            var name = part[..separator];
            var nameValue = part[(separator + 1)..];

            // The wildcard is the same as a missing dimension, therefore the key is normalized without it.
            if (IsWildcardValue(nameValue))
            {
                isCanonical = false;
                continue;
            }

            for (var i = 0; i < index; i++)
            {
                if (name.Equals(parsed[i].Key, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            if (index > 0 && Compare(parsed[index - 1].Key, name) > 0)
            {
                isCanonical = false;
            }

            parsed[index++] = new KeyValuePair<string, string>(name.ToString(), nameValue.ToString());
        }

        if (index == 0)
        {
            return true;
        }

        if (isCanonical)
        {
            // The key is already in the canonical form, so we can reuse the string.
            result = new PartitionKey(parsed, value);
            return true;
        }

        if (index < parsed.Length)
        {
            Array.Resize(ref parsed, index);
        }

        Sort(parsed);

        result = new PartitionKey(parsed, Format(parsed));
        return true;
    }

    public static bool IsWildcardValue(ReadOnlySpan<char> value)
    {
        return value.IsEmpty || value.SequenceEqual(WildcardText);
    }

    public bool Equals(PartitionKey other)
    {
        return string.Equals(text, other.text, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        return text?.GetHashCode(StringComparison.Ordinal) ?? 0;
    }

    public override string ToString()
    {
        return text ?? WildcardText;
    }

    private static void Sort(KeyValuePair<string, string>[] source)
    {
        // There are only a few dimensions, therefore an insertion sort is fast enough and does not allocate.
        for (var i = 1; i < source.Length; i++)
        {
            var current = source[i];
            var j = i - 1;

            while (j >= 0 && Compare(source[j].Key, current.Key) > 0)
            {
                source[j + 1] = source[j];
                j--;
            }

            source[j + 1] = current;
        }
    }

    private static int Compare(ReadOnlySpan<char> lhs, ReadOnlySpan<char> rhs)
    {
        return lhs.CompareTo(rhs, StringComparison.OrdinalIgnoreCase);
    }

    private static string Format(KeyValuePair<string, string>[] source)
    {
        var length = source.Length - 1;

        foreach (var (name, value) in source)
        {
            length += name.Length + value.Length + 1;
        }

        return string.Create(length, source, static (span, state) =>
        {
            var position = 0;

            foreach (var (name, value) in state)
            {
                if (position > 0)
                {
                    span[position++] = PartSeparator;
                }

                name.CopyTo(span[position..]);
                position += name.Length;

                span[position++] = ValueSeparator;

                value.CopyTo(span[position..]);
                position += value.Length;
            }
        });
    }
}
