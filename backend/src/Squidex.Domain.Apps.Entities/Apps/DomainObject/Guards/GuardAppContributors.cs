// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Domain.Apps.Entities.Billing;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Translations;
using Squidex.Infrastructure.Validation;
using Squidex.Shared.Identity;
using Squidex.Shared.Users;

namespace Squidex.Domain.Apps.Entities.Apps.DomainObject.Guards;

public static class GuardAppContributors
{
    public static async Task CanAssign(AssignContributor command, App app, IUserResolver users, Plan plan)
    {
        Guard.NotNull(command);

        var contributors = app.Contributors;

        await Validate.It(async e =>
        {
            if (!app.Roles.Contains(command.Role))
            {
                e(Not.Valid(nameof(command.Role)), nameof(command.Role));
            }

            if (string.IsNullOrWhiteSpace(command.ContributorId))
            {
                e(Not.Defined(nameof(command.ContributorId)), nameof(command.ContributorId));
            }
            else
            {
                var user = await users.FindByIdAsync(command.ContributorId);

                if (user == null)
                {
                    throw new DomainObjectNotFoundException(command.ContributorId);
                }

                if (!command.IgnoreActor && string.Equals(command.ContributorId, command.Actor?.Identifier, StringComparison.OrdinalIgnoreCase))
                {
                    throw new DomainForbiddenException(T.Get("apps.contributors.cannotChangeYourself"));
                }

                if (!command.IgnorePlans && !contributors.TryGetValue(command.ContributorId, out _))
                {
                    if (plan.MaxContributors > 0 && contributors.Count >= plan.MaxContributors)
                    {
                        e(T.Get("apps.contributors.maxReached"));
                    }
                }
            }
        });

        if (command.IgnoreActor)
        {
            return;
        }

        // Otherwise users who can only manage contributors could make anybody an owner.
        MustNotExceedPermissions(command, app, command.Role);

        if (contributors.TryGetValue(command.ContributorId, out var roleOld))
        {
            MustNotExceedPermissions(command, app, roleOld);
        }
    }

    public static void CanRemove(RemoveContributor command, App app)
    {
        Guard.NotNull(command);

        var contributors = app.Contributors;

        Validate.It(e =>
        {
            if (string.IsNullOrWhiteSpace(command.ContributorId))
            {
                e(Not.Defined(nameof(command.ContributorId)), nameof(command.ContributorId));
            }

            var ownerIds = contributors.Where(x => x.Value == Role.Owner).Select(x => x.Key).ToList();

            if (ownerIds.Count == 1 && ownerIds.Contains(command.ContributorId))
            {
                e(T.Get("apps.contributors.onlyOneOwner"));
            }
        });

        if (!contributors.ContainsKey(command.ContributorId))
        {
            throw new DomainObjectNotFoundException(command.ContributorId);
        }

        // Contributors can always leave the app.
        if (string.Equals(command.ContributorId, command.Actor?.Identifier, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        MustNotExceedPermissions(command, app, contributors[command.ContributorId]);
    }

    private static void MustNotExceedPermissions(AppCommand command, App app, string roleName)
    {
        // Internal commands do not have a user.
        if (command.User == null)
        {
            return;
        }

        // Unknown roles do not grant any permissions.
        if (!app.TryGetRole(roleName, false, out var role))
        {
            return;
        }

        var permissions = command.User.Claims.Permissions();

        if (!role.Permissions.All(permissions.Allows))
        {
            throw new DomainForbiddenException(T.Get("common.errorNoPermission"));
        }
    }
}
