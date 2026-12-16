// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Translations;
using Squidex.Shared.Identity;

namespace Squidex.Domain.Apps.Entities.Apps.DomainObject.Guards;

public static class GuardAppPermissions
{
    public static void MustNotExceedRole(AppCommand command, App app, string roleName)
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

        MustNotExceed(command, role);
    }

    public static void MustNotExceedPermissions(AppCommand command, App app, string[]? permissions)
    {
        // Internal commands do not have a user.
        if (command.User == null || permissions == null)
        {
            return;
        }

        var role = Role.WithPermissions("temp", permissions.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray()).ForApp(app.Name);

        MustNotExceed(command, role);
    }

    private static void MustNotExceed(AppCommand command, Role role)
    {
        var permissions = command.User!.Claims.Permissions();

        if (!role.Permissions.All(permissions.Allows))
        {
            throw new DomainForbiddenException(T.Get("common.errorNoPermission"));
        }
    }
}
