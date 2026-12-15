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

public sealed class ResolveFromPreviousPartitioning(App app) : IContentFieldConverter
{
    private readonly LanguagesConfig languages = app.Languages;
    private readonly PartitionResolver partitionResolver = app.PartitionResolver();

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
            foreach (var (key, value) in source)
            {
                // The value of a removed dimension value must not become the value for all dimensions.
                if (!PartitionKey.TryParse(key, out _))
                {
                    result[PartitionKey.WildcardText] = value;
                    break;
                }
            }
        }

        return result;
    }

    private ContentFieldData ResolveLocalized(ContentFieldData source)
    {
        if (source.TryGetNonNull(languages.Master, out _))
        {
            return source;
        }

        var result = new ContentFieldData();

        foreach (var (key, value) in source)
        {
            if (TryGetLanguage(key, out var language))
            {
                result[language] = value;
            }
        }

        if (source.TryGetNonNull(InvariantPartitioning.Key, out var master) || source.TryGetNonNull(PartitionKey.WildcardText, out master))
        {
            // The value for the master language is more specific than the value for all dimensions.
            result.TryAdd(languages.Master, master);
        }

        return result.Count > 0 ? result : source;
    }

    private bool TryGetLanguage(string key, out string language)
    {
        language = string.Empty;

        if (!PartitionKey.TryParse(key, out var partitionKey) || partitionKey.Dimensions.Length != 1)
        {
            return false;
        }

        var (dimensionKey, value) = partitionKey.Dimensions[0];

        if (!languages.Contains(value) || !IsLanguageDimension(dimensionKey))
        {
            return false;
        }

        language = value;
        return true;
    }

    private bool IsLanguageDimension(string key)
    {
        // The previous partition is not known and could be deleted, therefore the default name is also accepted.
        if (key == Partitioning.Language.Key)
        {
            return true;
        }

        return app.Partitions.Values.SelectMany(x => x.Dimensions).Any(x => x.IsLanguage && x.Key == key);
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
