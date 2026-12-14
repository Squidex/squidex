// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Infrastructure.Queries;

#pragma warning disable SA1313 // Parameter names should begin with lower-case letter

namespace Squidex.Domain.Apps.Entities.Contents.Queries;

internal sealed class PartitionQueryVisitor : TransformVisitor<ClrValue, PartitionQueryVisitor.Args>
{
    private const string DataField = "data";

    public static readonly PartitionQueryVisitor Instance = new PartitionQueryVisitor();

    public record struct Args(Schema Schema, PartitionResolver PartitionResolver, IReadOnlyDictionary<string, string> Coordinate);

    private PartitionQueryVisitor()
    {
    }

    public static FilterNode<ClrValue>? Visit(FilterNode<ClrValue> filter, Context context, Schema schema)
    {
        var coordinate = context.Partitions();

        if (coordinate == null || context.App.Partitions.Count == 0)
        {
            return filter;
        }

        var args = new Args(schema, context.App.PartitionResolver(), coordinate);

        return filter.Accept(Instance, args);
    }

    public override FilterNode<ClrValue>? Visit(CompareFilter<ClrValue> nodeIn, Args args)
    {
        var path = nodeIn.Path;

        if (path.Count < 3 || !string.Equals(path[0], DataField, StringComparison.Ordinal))
        {
            return nodeIn;
        }

        if (!args.Schema.FieldsByName.TryGetValue(path[1], out var field))
        {
            return nodeIn;
        }

        if (args.PartitionResolver(field.Partitioning) is not CustomPartitioning partitioning)
        {
            return nodeIn;
        }

        string? language = null;

        // Without a language the resolved value is invariant. Otherwise only the language keys are resolved.
        if (!partitioning.HasLanguage)
        {
            if (path[2] != InvariantPartitioning.Key)
            {
                return nodeIn;
            }
        }
        else if (partitioning.Languages.Contains(path[2]))
        {
            language = path[2];
        }
        else
        {
            return nodeIn;
        }

        var candidates = partitioning.GetCandidates(language, args.Coordinate);

        // The resolved value is the first candidate with a value, so each candidate only matches if all previous candidates are not set.
        var terms = new List<FilterNode<ClrValue>>(candidates.Count + 1);

        for (var i = 0; i < candidates.Count; i++)
        {
            var conditions = new List<FilterNode<ClrValue>>(i + 2)
            {
                ClrFilter.Exists(ValuePath(path, candidates[i])),
                nodeIn with { Path = ValuePath(path, candidates[i], true) },
            };

            for (var j = 0; j < i; j++)
            {
                conditions.Add(ClrFilter.Not(ClrFilter.Exists(ValuePath(path, candidates[j]))));
            }

            terms.Add(ClrFilter.And(conditions));
        }

        // These operators also match if no candidate has a value.
        if (nodeIn.Operator is CompareOperator.Empty or CompareOperator.NotEquals)
        {
            terms.Add(ClrFilter.And(candidates.Select(x => (FilterNode<ClrValue>)ClrFilter.Not(ClrFilter.Exists(ValuePath(path, x)))).ToList()));
        }

        return ClrFilter.Or(terms);
    }

    private static PropertyPath ValuePath(PropertyPath path, string key, bool withRest = false)
    {
        var result = new List<string>(path.Count)
        {
            path[0],
            path[1],
            key,
        };

        if (withRest)
        {
            result.AddRange(path.Skip(3));
        }

        return result;
    }
}
