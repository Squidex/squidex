// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Security.Claims;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Domain.Apps.Core.TestHelpers;
using Squidex.Domain.Apps.Entities.Schemas.Commands;
using Squidex.Domain.Apps.Entities.TestHelpers;
using Squidex.Infrastructure;

namespace Squidex.Domain.Apps.Entities.Schemas.DomainObject.Guards;

public class GuardSchemaScriptsTests : GivenContext, IClassFixture<TranslationsFixture>
{
    private readonly SchemaScripts scripts = new SchemaScripts { Query = "ctx.data = null;" };

    [Fact]
    public void CanCreate_should_throw_exception_if_scripts_defined_without_permission()
    {
        var command = new CreateSchema { Name = "new-schema", Scripts = scripts, AppId = AppId, User = UserWithUpdatePermission() };

        Assert.Throws<DomainForbiddenException>(() => GuardSchemaScripts.CanCreate(command));
    }

    [Fact]
    public void CanCreate_should_not_throw_exception_if_scripts_defined_with_permission()
    {
        var command = new CreateSchema { Name = "new-schema", Scripts = scripts, AppId = AppId, User = UserWithScriptsPermission("new-schema") };

        GuardSchemaScripts.CanCreate(command);
    }

    [Fact]
    public void CanCreate_should_not_throw_exception_if_scripts_empty_without_permission()
    {
        var command = new CreateSchema { Name = "new-schema", Scripts = new SchemaScripts { Query = " " }, AppId = AppId, User = UserWithUpdatePermission() };

        GuardSchemaScripts.CanCreate(command);
    }

    [Fact]
    public void CanCreate_should_not_throw_exception_if_created_by_system()
    {
        var command = new CreateSchema { Name = "new-schema", Scripts = scripts, AppId = AppId };

        GuardSchemaScripts.CanCreate(command);
    }

    [Fact]
    public void CanSynchronize_should_throw_exception_if_scripts_changed_without_permission()
    {
        var command = new SynchronizeSchema { Scripts = scripts, AppId = AppId, User = UserWithUpdatePermission() };

        Assert.Throws<DomainForbiddenException>(() => GuardSchemaScripts.CanSynchronize(command, Schema));
    }

    [Fact]
    public void CanSynchronize_should_throw_exception_if_scripts_removed_without_permission()
    {
        Schema = Schema with { Scripts = scripts };

        var command = new SynchronizeSchema { Scripts = null, AppId = AppId, User = UserWithUpdatePermission() };

        Assert.Throws<DomainForbiddenException>(() => GuardSchemaScripts.CanSynchronize(command, Schema));
    }

    [Fact]
    public void CanSynchronize_should_not_throw_exception_if_scripts_not_changed_without_permission()
    {
        Schema = Schema with { Scripts = scripts };

        var command = new SynchronizeSchema { Scripts = scripts with { }, AppId = AppId, User = UserWithUpdatePermission() };

        GuardSchemaScripts.CanSynchronize(command, Schema);
    }

    [Fact]
    public void CanSynchronize_should_not_throw_exception_if_scripts_changed_with_permission()
    {
        var command = new SynchronizeSchema { Scripts = scripts, AppId = AppId, User = UserWithScriptsPermission(Schema.Name) };

        GuardSchemaScripts.CanSynchronize(command, Schema);
    }

    [Fact]
    public void CanSynchronize_should_not_throw_exception_if_synchronized_by_system()
    {
        var command = new SynchronizeSchema { Scripts = scripts, AppId = AppId };

        GuardSchemaScripts.CanSynchronize(command, Schema);
    }

    private ClaimsPrincipal UserWithUpdatePermission()
    {
        return Mocks.FrontendUser(null, $"squidex.apps.{AppId.Name}.schemas.*.update", $"squidex.apps.{AppId.Name}.schemas.create");
    }

    private ClaimsPrincipal UserWithScriptsPermission(string schemaName)
    {
        return Mocks.FrontendUser(null, $"squidex.apps.{AppId.Name}.schemas.{schemaName}.scripts");
    }
}
