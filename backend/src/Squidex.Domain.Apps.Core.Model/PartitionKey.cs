// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.ObjectPool;

namespace Squidex.Domain.Apps.Core;

public readonly record struct PartitionKey
{
    public const string WildcardText = "*";
    public const char PartSeparator = ';';
    public const char ValueSeparator = '=';

    public static readonly PartitionKey Wildcard;

    private readonly string? text;

    public bool IsWildcard
    {
        get
        {
            // The default value has no dimensions and is therefore the wildcard.
            return text == null;
        }
    }

    private PartitionKey(string text)
    {
        this.text = text;
    }

    public static PartitionKey CreateFromValues(IEnumerable<string> values)
    {
        var parsedDimensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Each value has the format "name=value" or is a full key. The last value of a dimension wins, invalid values are ignored.
        foreach (var value in values.SelectMany(x => x.Split(PartSeparator)))
        {
            var separator = value.IndexOf(ValueSeparator, StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            var name = value[..separator].Trim();
            if (name.Length == 0)
            {
                continue;
            }

            parsedDimensions[name] = value[(separator + 1)..].Trim();
        }

        return Create(parsedDimensions.ToArray());
    }

    public static PartitionKey Create(ReadOnlySpan<KeyValuePair<string, string>> source)
    {
        var result = new List<KeyValuePair<string, string>>(source.Length);

        // Dimensions without a value or with the wildcard are not set and therefore omitted.
        foreach (var dimension in source)
        {
            if (IsWildcardValue(dimension.Value))
            {
                continue;
            }

            // The text is the only source for the dimensions, therefore it must be possible to parse it again.
            if (!IsValidName(dimension.Key) || dimension.Value.Contains(PartSeparator, StringComparison.Ordinal))
            {
                throw new ArgumentException($"Dimension '{dimension.Key}' with value '{dimension.Value}' is not valid.", nameof(source));
            }

            result.Add(dimension);
        }

        if (result.Count == 0)
        {
            return Wildcard;
        }

        result.Sort((lhs, rhs) => Compare(lhs.Key, rhs.Key));

        return new PartitionKey(Format(result));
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

        var isSorted = true;
        var previousName = ReadOnlySpan<char>.Empty;

        foreach (var (name, nameValue) in new PartitionKey(value))
        {
            // Each dimension needs an explicit value, a missing dimension is written by omitting it.
            if (name.IsEmpty || IsWildcardValue(nameValue))
            {
                return false;
            }

            var order = Compare(previousName, name);
            if (order == 0)
            {
                return false;
            }

            if (order > 0)
            {
                isSorted = false;
            }

            previousName = name;
        }

        // The key is usually already in the canonical form, so we can reuse the string.
        if (isSorted)
        {
            result = new PartitionKey(value);
            return true;
        }

        return TryParseUnsorted(value, out result);
    }

    private static bool TryParseUnsorted(string value, out PartitionKey result)
    {
        result = Wildcard;

        var dimensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, nameValue) in new PartitionKey(value))
        {
            if (!dimensions.TryAdd(name.ToString(), nameValue.ToString()))
            {
                return false;
            }
        }

        result = Create(dimensions.ToArray());
        return true;
    }

    public static bool IsWildcardValue(ReadOnlySpan<char> value)
    {
        return value.IsEmpty || value is WildcardText;
    }

    public PartitionKeyEnumerator GetEnumerator()
    {
        return new PartitionKeyEnumerator(text);
    }

    public override string ToString()
    {
        return text ?? WildcardText;
    }

    private static bool IsValidName(ReadOnlySpan<char> name)
    {
        return !name.IsEmpty && !name.ContainsAny(PartSeparator, ValueSeparator);
    }

    private static int Compare(ReadOnlySpan<char> lhs, ReadOnlySpan<char> rhs)
    {
        return lhs.CompareTo(rhs, StringComparison.OrdinalIgnoreCase);
    }

    private static string Format(List<KeyValuePair<string, string>> source)
    {
        var sb = DefaultPools.StringBuilder.Get();
        try
        {
            foreach (var (name, value) in source)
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
        finally
        {
            DefaultPools.StringBuilder.Return(sb);
        }
    }
}
