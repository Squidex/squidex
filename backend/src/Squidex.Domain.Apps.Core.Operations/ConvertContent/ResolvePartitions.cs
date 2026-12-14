// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Domain.Apps.Core.ConvertContent;

public sealed class ResolvePartitions(PartitionResolver partitionResolver, PartitionKey requested) : IContentFieldConverter
{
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

        JsonValue? resolved = null;

        foreach (var candidate in partitioning.GetCandidates(requested))
        {
            if (source.TryGetNonNull(candidate.ToString(), out var value))
            {
                resolved = value;
                break;
            }
        }

        // The resolved value has the shape of an invariant field. The source is reused to avoid allocations.
        source.Clear();

        if (resolved != null)
        {
            source[InvariantPartitioning.Key] = resolved.Value;
        }

        return source;
    }
}
