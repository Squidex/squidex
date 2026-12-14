// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Diagnostics.Contracts;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Collections;

namespace Squidex.Domain.Apps.Core.Apps;

public sealed class AppPartitions : ReadonlyDictionary<string, AppPartition>
{
    public static readonly AppPartitions Empty = new AppPartitions();

    private AppPartitions()
    {
    }

    public AppPartitions(IDictionary<string, AppPartition> inner)
        : base(inner)
    {
    }

    [Pure]
    public AppPartitions Remove(string key)
    {
        Guard.NotNullOrEmpty(key);

        if (!this.TryRemove(key, out var updated))
        {
            return this;
        }

        return new AppPartitions(updated);
    }

    [Pure]
    public AppPartitions Add(string key, string? name = null)
    {
        Guard.NotNullOrEmpty(key);

        // New partitions start like the language partitioning. The language dimension can be removed later.
        var newPartition = new AppPartition(name, ReadonlyList.Create(new AppPartitionDimension(Partitioning.Language.Key, IsLanguage: true)));

        if (!this.TryAdd(key, newPartition, out var updated))
        {
            return this;
        }

        return new AppPartitions(updated);
    }

    [Pure]
    public AppPartitions Update(string key, string? name, ReadonlyList<AppPartitionDimension>? dimensions)
    {
        Guard.NotNullOrEmpty(key);

        if (!TryGetValue(key, out var partition))
        {
            return this;
        }

        var newPartition = partition with
        {
            Name = name,
            Dimensions = dimensions ?? partition.Dimensions,
        };

        if (!this.TrySet(key, newPartition, out var updated))
        {
            return this;
        }

        return new AppPartitions(updated);
    }
}
