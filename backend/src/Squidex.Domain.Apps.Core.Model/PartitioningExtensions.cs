// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;

namespace Squidex.Domain.Apps.Core;

public static class PartitioningExtensions
{
    private static readonly HashSet<string> AllowedPartitions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Partitioning.Language.Key,
        Partitioning.Invariant.Key,
    };

    public static bool IsValidPartitioning(this string? value, AppPartitions partitions)
    {
        return value == null || AllowedPartitions.Contains(value) || partitions.ContainsKey(value);
    }
}
