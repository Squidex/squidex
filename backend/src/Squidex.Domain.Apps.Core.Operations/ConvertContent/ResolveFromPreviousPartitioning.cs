// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.Schemas;

namespace Squidex.Domain.Apps.Core.ConvertContent;

public sealed class ResolveFromPreviousPartitioning(LanguagesConfig languages, PartitionResolver partitionResolver) : IContentFieldConverter
{
    public ContentFieldData? ConvertFieldAfter(IRootField field, ContentFieldData source)
    {
        if (field.Partitioning.Equals(Partitioning.Invariant))
        {
            return ResolveInvariant(source);
        }

        if (partitionResolver(field.Partitioning) is CustomPartitioning partitioning)
        {
            return ResolveCustom(source, partitioning);
        }

        return ResolveLocalized(source);
    }

    private ContentFieldData ResolveCustom(ContentFieldData source, CustomPartitioning partitioning)
    {
        if (source.Keys.All(partitioning.Contains))
        {
            return source;
        }

        var result = new ContentFieldData();

        // Unknown keys are rejected by the validation, therefore they are not returned, like removed languages.
        foreach (var (key, value) in source)
        {
            if (partitioning.Contains(key))
            {
                result[key] = value;
            }
        }

        if (!result.ContainsKey(PartitionKey.WildcardText))
        {
            if (source.TryGetNonNull(InvariantPartitioning.Key, out var value) || source.TryGetNonNull(languages.Master, out value))
            {
                result[PartitionKey.WildcardText] = value;
            }
        }

        var languageDimension = partitioning.Dimensions.FirstOrDefault(x => x.IsLanguage);
        if (languageDimension != null)
        {
            foreach (var (key, value) in source)
            {
                // The master language is already used as value for all dimensions.
                if (languages.Contains(key) && !languages.IsMaster(key))
                {
                    result.TryAdd(PartitionKey.Create([new KeyValuePair<string, string>(languageDimension.Key, key)]).ToString(), value);
                }
            }
        }

        if (result.Count == 0)
        {
            result[PartitionKey.WildcardText] = source.First().Value;
        }

        return result;
    }

    private ContentFieldData ResolveLocalized(ContentFieldData source)
    {
        if (source.TryGetNonNull(languages.Master, out _))
        {
            return source;
        }

        if (source.TryGetNonNull(InvariantPartitioning.Key, out var value) || source.TryGetNonNull(PartitionKey.WildcardText, out value))
        {
            source = new ContentFieldData
            {
                [languages.Master] = value,
            };
        }

        return source;
    }

    private ContentFieldData ResolveInvariant(ContentFieldData source)
    {
        if (source.TryGetNonNull(InvariantPartitioning.Key, out _))
        {
            return source;
        }

        if (source.TryGetNonNull(languages.Master, out var value) || source.TryGetNonNull(PartitionKey.WildcardText, out value))
        {
            source.Clear();
            source[InvariantPartitioning.Key] = value;

            return source;
        }

        if (source.Count > 0)
        {
            var first = source.First().Value;

            source.Clear();
            source[InvariantPartitioning.Key] = first;

            return source;
        }

        source.Clear();

        return source;
    }
}
