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
    private readonly Dictionary<string, IReadOnlyList<PartitionKey>> candidates = [];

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

        // The resolved value has the shape of an invariant field.
        var result = new ContentFieldData();

        foreach (var key in GetCandidates(partitioning))
        {
            if (source.TryGetNonNull(key.ToString(), out var value))
            {
                result[InvariantPartitioning.Key] = value;
                break;
            }
        }

        return result;
    }

    private IReadOnlyList<PartitionKey> GetCandidates(CustomPartitioning partitioning)
    {
        if (!candidates.TryGetValue(partitioning.Key, out var result))
        {
            result = partitioning.GetCandidates(coordinate);

            candidates[partitioning.Key] = result;
        }

        return result;
    }
}
