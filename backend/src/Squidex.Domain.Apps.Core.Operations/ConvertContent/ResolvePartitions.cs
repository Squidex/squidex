// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.Schemas;

namespace Squidex.Domain.Apps.Core.ConvertContent;

public sealed class ResolvePartitions(PartitionResolver partitionResolver, IReadOnlyDictionary<string, string> coordinate) : IContentFieldConverter
{
    private readonly Dictionary<(string Partition, string? Language), IReadOnlyList<string>> candidates = [];

    public HashSet<string>? FieldNames { get; init; }

    public ContentFieldData? ConvertFieldAfter(IRootField field, ContentFieldData source)
    {
        if (FieldNames?.Contains(field.Name) == false)
        {
            // If the fields are set, we only enrich the given matching field names.
            return source;
        }

        if (partitionResolver(field.Partitioning) is not CustomPartitioning partitioning)
        {
            return source;
        }

        var result = new ContentFieldData();

        // Without a language, the result has the shape of an invariant field.
        if (!partitioning.HasLanguage)
        {
            Resolve(partitioning, null, InvariantPartitioning.Key, source, result);
            return result;
        }

        // The result has the same shape as a localized field, with one resolved value per language.
        foreach (var language in partitioning.AllKeys)
        {
            Resolve(partitioning, language, language, source, result);
        }

        return result;
    }

    private void Resolve(CustomPartitioning partitioning, string? language, string targetKey, ContentFieldData source, ContentFieldData result)
    {
        foreach (var key in GetCandidates(partitioning, language))
        {
            if (source.TryGetNonNull(key, out var value))
            {
                result[targetKey] = value;
                return;
            }
        }
    }

    private IReadOnlyList<string> GetCandidates(CustomPartitioning partitioning, string? language)
    {
        var cacheKey = (partitioning.Key, language);

        if (!candidates.TryGetValue(cacheKey, out var result))
        {
            result = partitioning.GetCandidates(language, coordinate);

            candidates[cacheKey] = result;
        }

        return result;
    }
}
