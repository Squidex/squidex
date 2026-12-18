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
using Squidex.Infrastructure.Validation;

namespace Squidex.Domain.Apps.Entities.Apps.DomainObject.Guards;

public static class GuardAppClients
{
    public static void CanAttach(AttachClient command, App app)
    {
        Guard.NotNull(command);

        Validate.It(e =>
        {
            var clients = app.Clients;

            if (string.IsNullOrWhiteSpace(command.Id))
            {
                e(Not.Defined("ClientId"), nameof(command.Id));
            }
            else if (clients.ContainsKey(command.Id))
            {
                e(T.Get("apps.clients.idAlreadyExists"));
            }
        });

        // The secret is returned to the caller, who could then use the client with all of its permissions.
        GuardAppPermissions.MustNotExceedRole(command, app, command.Role ?? Role.Editor);
    }

    public static void CanRevoke(RevokeClient command, App app)
    {
        Guard.NotNull(command);

        GetClientOrThrow(app.Clients, command.Id);

        Validate.It(e =>
        {
            if (string.IsNullOrWhiteSpace(command.Id))
            {
                e(Not.Defined("ClientId"), nameof(command.Id));
            }
        });
    }

    public static void CanRegenerateSecret(RegenerateClientSecret command, App app)
    {
        Guard.NotNull(command);

        var client = GetClientOrThrow(app.Clients, command.Id);

        Validate.It(e =>
        {
            if (string.IsNullOrWhiteSpace(command.Id))
            {
                e(Not.Defined("ClientId"), nameof(command.Id));
            }
        });

        // The new secret is returned to the caller, who could then use the client with all of its permissions.
        if (client != null)
        {
            GuardAppPermissions.MustNotExceedRole(command, app, client.Role);
        }
    }

    public static void CanUpdate(UpdateClient command, App app)
    {
        Guard.NotNull(command);

        var client = GetClientOrThrow(app.Clients, command.Id);

        Validate.It(e =>
        {
            if (string.IsNullOrWhiteSpace(command.Id))
            {
                e(Not.Defined("ClientId"), nameof(command.Id));
            }

            if (command.Role != null && !app.Roles.Contains(command.Role))
            {
                e(Not.Valid(nameof(command.Role)), nameof(command.Role));
            }

            if (command.ApiCallsLimit is < 0)
            {
                e(Not.GreaterEqualsThan(nameof(command.ApiCallsLimit), "0"), nameof(command.ApiCallsLimit));
            }

            if (command.ApiTrafficLimit is < 0)
            {
                e(Not.GreaterEqualsThan(nameof(command.ApiTrafficLimit), "0"), nameof(command.ApiTrafficLimit));
            }
        });

        if (client == null)
        {
            return;
        }

        var isRoleChanged = command.Role != null && command.Role != client.Role;
        var isAnonymousEnabled = command.AllowAnonymous == true && !client.AllowAnonymous;

        if (!isRoleChanged && !isAnonymousEnabled)
        {
            return;
        }

        // Otherwise users who can only manage clients could use a client with more permissions than they have.
        GuardAppPermissions.MustNotExceedRole(command, app, command.Role ?? client.Role);
        GuardAppPermissions.MustNotExceedRole(command, app, client.Role);
    }

    private static AppClient? GetClientOrThrow(AppClients clients, string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        if (!clients.TryGetValue(id, out var client))
        {
            throw new DomainObjectNotFoundException(id);
        }

        return client;
    }
}
