// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Collections;

#pragma warning disable SA1313 // Parameter names should begin with lower-case letter

namespace Squidex.Domain.Apps.Core.Apps;

public sealed record AppPartitionDimension(string Key, string? Name = null, bool IsLanguage = false, ReadonlyList<AppPartitionValue>? Values = null)
{
    // The values of the language dimension are the languages of the app.
    public ReadonlyList<AppPartitionValue> Values { get; } = Values ?? [];

    public bool HasValue(string key)
    {
        return FindValue(key) != null;
    }

    public IEnumerable<string> GetPriorities(string key)
    {
        var value = FindValue(key);
        var master = Values.FirstOrDefault(x => x.IsMaster);

        if (value == null)
        {
            yield break;
        }

        yield return value.Key;

        // Like for languages, only the direct fallbacks are used.
        foreach (var fallback in value.Fallback)
        {
            if (fallback != value.Key && fallback != master?.Key && HasValue(fallback))
            {
                yield return fallback;
            }
        }

        // The master value is used after the fallbacks, but before the wildcard.
        if (master != null && master != value)
        {
            yield return master.Key;
        }
    }

    private AppPartitionValue? FindValue(string key)
    {
        return Values.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.Ordinal));
    }
}
