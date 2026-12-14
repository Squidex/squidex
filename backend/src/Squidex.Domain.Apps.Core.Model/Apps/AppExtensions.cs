// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Squidex.Infrastructure;

namespace Squidex.Domain.Apps.Core.Apps;

public static class AppExtensions
{
    private static readonly ConditionalWeakTable<App, PartitionResolver> PartitionResolvers = [];

    public static NamedId<DomainId> NamedId(this App app)
    {
        return new NamedId<DomainId>(app.Id, app.Name);
    }

    public static PartitionResolver PartitionResolver(this App app)
    {
        // Apps are immutable, therefore the resolver and the cached candidates of the partitions can be reused for the same instance.
        return PartitionResolvers.GetValue(app, CreatePartitionResolver);
    }

    private static PartitionResolver CreatePartitionResolver(App app)
    {
        var languages = app.Languages;

        if (app.Partitions.Count == 0)
        {
            return languages.ToResolver();
        }

        var custom = app.Partitions.ToDictionary(x => x.Key, x => new CustomPartitioning(x.Key, x.Value, languages), StringComparer.OrdinalIgnoreCase);

        return partitioning =>
        {
            if (partitioning.Equals(Partitioning.Invariant))
            {
                return InvariantPartitioning.Instance;
            }

            // Unknown partitions, e.g. after a partition has been deleted, fall back to the languages.
            return custom.GetValueOrDefault(partitioning.Key) ?? (IFieldPartitioning)languages;
        };
    }

    public static string DisplayName(this App app)
    {
        return app.Label.Or(app.Name);
    }

    public static bool TryGetContributorRole(this App app, string id, bool isFrontend, [MaybeNullWhen(false)] out Role role)
    {
        role = null;

        return app.Contributors.TryGetValue(id, out var roleName) && app.TryGetRole(roleName, isFrontend, out role);
    }

    public static bool TryGetClientRole(this App app, string id, bool isFrontend, [MaybeNullWhen(false)] out Role role)
    {
        role = null;

        return app.Clients.TryGetValue(id, out var client) && app.TryGetRole(client.Role, isFrontend, out role);
    }

    public static bool TryGetRole(this App app, string roleName, bool isFrontend, [MaybeNullWhen(false)] out Role role)
    {
        return app.Roles.TryGet(app.Name, roleName, isFrontend, out role);
    }
}
