// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Domain.Apps.Entities.Schemas.Commands;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Translations;
using Squidex.Shared;
using Squidex.Shared.Identity;

namespace Squidex.Domain.Apps.Entities.Schemas.DomainObject.Guards;

public static class GuardSchemaScripts
{
    public static void CanCreate(CreateSchema command)
    {
        Guard.NotNull(command);

        // Without scripts the schema is the same as if it would have been created without them.
        if (command.Scripts == null || IsEmpty(command.Scripts))
        {
            return;
        }

        MustHavePermission(command, command.Name);
    }

    public static void CanSynchronize(SynchronizeSchema command, Schema schema)
    {
        Guard.NotNull(command);

        // The synchronization replaces missing scripts with empty scripts.
        var scripts = command.Scripts ?? new SchemaScripts();

        if (scripts.Equals(schema.Scripts))
        {
            return;
        }

        MustHavePermission(command, schema.Name);
    }

    private static void MustHavePermission(SchemaCommandBase command, string schemaName)
    {
        // Commands without a user are created by the system itself and are not restricted.
        if (command.User == null)
        {
            return;
        }

        var permissions = command.User.Claims.Permissions();

        if (!permissions.Allows(PermissionIds.AppSchemasScripts, command.AppId.Name, schemaName))
        {
            throw new DomainForbiddenException(T.Get("common.errorNoPermission"));
        }
    }

    private static bool IsEmpty(SchemaScripts scripts)
    {
        string?[] values =
        [
            scripts.Change,
            scripts.Create,
            scripts.Delete,
            scripts.Index,
            scripts.Query,
            scripts.QueryPre,
            scripts.Update,
        ];

        return values.All(string.IsNullOrWhiteSpace);
    }
}
