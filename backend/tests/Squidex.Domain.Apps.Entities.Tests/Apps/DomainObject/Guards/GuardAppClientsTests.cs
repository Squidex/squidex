// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Security.Claims;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.TestHelpers;
using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Domain.Apps.Entities.TestHelpers;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Validation;

namespace Squidex.Domain.Apps.Entities.Apps.DomainObject.Guards;

public class GuardAppClientsTests : GivenContext, IClassFixture<TranslationsFixture>
{
    [Fact]
    public void CanAttach_should_throw_execption_if_client_id_is_null()
    {
        var command = new AttachClient();

        ValidationAssert.Throws(() => GuardAppClients.CanAttach(command, App),
            new ValidationError("Client ID is required.", "Id"));
    }

    [Fact]
    public void CanAttach_should_throw_exception_if_client_already_exists()
    {
        var command = new AttachClient { Id = "android" };

        App = App with
        {
            Clients = AppClients.Empty.Add("android", "secret"),
        };

        ValidationAssert.Throws(() => GuardAppClients.CanAttach(command, App),
            new ValidationError("A client with the same id already exists."));
    }

    [Fact]
    public void CanAttach_should_not_throw_exception_if_client_is_free()
    {
        var command = new AttachClient { Id = "ios" };

        App = App with
        {
            Clients = AppClients.Empty.Add("android", "secret"),
        };

        GuardAppClients.CanAttach(command, App);
    }

    [Fact]
    public void CanRevoke_should_throw_execption_if_client_id_is_null()
    {
        var command = new RevokeClient();

        ValidationAssert.Throws(() => GuardAppClients.CanRevoke(command, App),
            new ValidationError("Client ID is required.", "Id"));
    }

    [Fact]
    public void CanRevoke_should_throw_exception_if_client_is_not_found()
    {
        var command = new RevokeClient { Id = "ios" };

        Assert.Throws<DomainObjectNotFoundException>(() => GuardAppClients.CanRevoke(command, App));
    }

    [Fact]
    public void CanRevoke_should_not_throw_exception_if_client_is_found()
    {
        var command = new RevokeClient { Id = "ios" };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        GuardAppClients.CanRevoke(command, App);
    }

    [Fact]
    public void CanRegenerateSecret_should_throw_execption_if_client_id_is_null()
    {
        var command = new RegenerateClientSecret();

        ValidationAssert.Throws(() => GuardAppClients.CanRegenerateSecret(command, App),
            new ValidationError("Client ID is required.", "Id"));
    }

    [Fact]
    public void CanRegenerateSecret_should_throw_exception_if_client_is_not_found()
    {
        var command = new RegenerateClientSecret { Id = "ios" };

        Assert.Throws<DomainObjectNotFoundException>(() => GuardAppClients.CanRegenerateSecret(command, App));
    }

    [Fact]
    public void CanRegenerateSecret_should_not_throw_exception_if_client_is_found()
    {
        var command = new RegenerateClientSecret { Id = "ios" };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        GuardAppClients.CanRegenerateSecret(command, App);
    }

    [Fact]
    public void CanUpdate_should_throw_execption_if_client_id_is_null()
    {
        var command = new UpdateClient { Name = "iOS" };

        ValidationAssert.Throws(() => GuardAppClients.CanUpdate(command, App),
            new ValidationError("Client ID is required.", "Id"));
    }

    [Fact]
    public void UpdateClient_should_throw_exception_if_client_is_not_found()
    {
        var command = new UpdateClient { Id = "ios", Name = "iOS" };

        Assert.Throws<DomainObjectNotFoundException>(() => GuardAppClients.CanUpdate(command, App));
    }

    [Fact]
    public void UpdateClient_should_throw_exception_if_client_has_invalid_role()
    {
        var command = new UpdateClient { Id = "ios", Role = "Invalid" };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        ValidationAssert.Throws(() => GuardAppClients.CanUpdate(command, App),
            new ValidationError("Role is not a valid value.", "Role"));
    }

    [Fact]
    public void UpdateClient_should_throw_exception_if_api_calls_limit_is_less_than_zero()
    {
        var command = new UpdateClient { Id = "ios", ApiCallsLimit = -10 };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        ValidationAssert.Throws(() => GuardAppClients.CanUpdate(command, App),
            new ValidationError("ApiCallsLimit must be greater or equal to 0.", "ApiCallsLimit"));
    }

    [Fact]
    public void UpdateClient_should_throw_exception_if_api_traffic_limit_is_less_than_zero()
    {
        var command = new UpdateClient { Id = "ios", ApiTrafficLimit = -10 };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        ValidationAssert.Throws(() => GuardAppClients.CanUpdate(command, App),
            new ValidationError("ApiTrafficLimit must be greater or equal to 0.", "ApiTrafficLimit"));
    }

    [Fact]
    public void UpdateClient_should_not_throw_exception_if_client_has_same_name()
    {
        var command = new UpdateClient { Id = "ios", Name = "ios" };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        GuardAppClients.CanUpdate(command, App);
    }

    [Fact]
    public void UpdateClient_not_should_throw_exception_if_client_has_same_role()
    {
        var command = new UpdateClient { Id = "ios", Role = Role.Editor };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        GuardAppClients.CanUpdate(command, App);
    }

    [Fact]
    public void UpdateClient_should_not_throw_exception_if_command_is_valid()
    {
        var command = new UpdateClient { Id = "ios", Name = "iOS", Role = Role.Reader };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret"),
        };

        GuardAppClients.CanUpdate(command, App);
    }

    [Fact]
    public void UpdateClient_should_throw_exception_if_new_role_has_more_permissions_than_user()
    {
        var command = new UpdateClient { Id = "ios", Role = Role.Owner, User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Reader),
        };

        Assert.Throws<DomainForbiddenException>(() => GuardAppClients.CanUpdate(command, App));
    }

    [Fact]
    public void UpdateClient_should_throw_exception_if_old_role_has_more_permissions_than_user()
    {
        var command = new UpdateClient { Id = "ios", Role = Role.Reader, User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Owner),
        };

        Assert.Throws<DomainForbiddenException>(() => GuardAppClients.CanUpdate(command, App));
    }

    [Fact]
    public void UpdateClient_should_not_throw_exception_if_roles_do_not_exceed_permissions_of_user()
    {
        var command = new UpdateClient { Id = "ios", Role = Role.Reader, User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Reader),
        };

        GuardAppClients.CanUpdate(command, App);
    }

    [Fact]
    public void UpdateClient_should_not_throw_exception_if_only_name_of_more_powerful_client_changes()
    {
        var command = new UpdateClient { Id = "ios", Name = "iOS", User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Owner),
        };

        GuardAppClients.CanUpdate(command, App);
    }

    [Fact]
    public void UpdateClient_should_not_throw_exception_if_user_is_owner()
    {
        var command = new UpdateClient { Id = "ios", Role = Role.Owner, User = Mocks.FrontendUser(permissions: "squidex.apps.my-app.*") };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Reader),
        };

        GuardAppClients.CanUpdate(command, App);
    }

    [Fact]
    public void CanRegenerateSecret_should_throw_exception_if_client_has_more_permissions_than_user()
    {
        var command = new RegenerateClientSecret { Id = "ios", User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Owner),
        };

        Assert.Throws<DomainForbiddenException>(() => GuardAppClients.CanRegenerateSecret(command, App));
    }

    [Fact]
    public void CanRegenerateSecret_should_not_throw_exception_if_client_does_not_exceed_permissions_of_user()
    {
        var command = new RegenerateClientSecret { Id = "ios", User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Reader),
        };

        GuardAppClients.CanRegenerateSecret(command, App);
    }

    [Fact]
    public void CanAttach_should_throw_exception_if_default_role_has_more_permissions_than_user()
    {
        var command = new AttachClient { Id = "ios", User = ClientsManager() };

        Assert.Throws<DomainForbiddenException>(() => GuardAppClients.CanAttach(command, App));
    }

    [Fact]
    public void CanAttach_should_not_throw_exception_if_role_does_not_exceed_permissions_of_user()
    {
        var command = new AttachClient { Id = "ios", Role = Role.Reader, User = ClientsManager() };

        GuardAppClients.CanAttach(command, App);
    }

    [Fact]
    public void UpdateClient_should_throw_exception_if_anonymous_access_enabled_for_more_powerful_client()
    {
        var command = new UpdateClient { Id = "ios", AllowAnonymous = true, User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Owner),
        };

        Assert.Throws<DomainForbiddenException>(() => GuardAppClients.CanUpdate(command, App));
    }

    [Fact]
    public void UpdateClient_should_not_throw_exception_if_anonymous_access_enabled_for_less_powerful_client()
    {
        var command = new UpdateClient { Id = "ios", AllowAnonymous = true, User = ClientsManager() };

        App = App with
        {
            Clients = AppClients.Empty.Add("ios", "secret", Role.Reader),
        };

        GuardAppClients.CanUpdate(command, App);
    }

    private static ClaimsPrincipal ClientsManager()
    {
        return Mocks.FrontendUser(permissions: ["squidex.apps.my-app.clients", "squidex.apps.my-app.contents.*.read", "squidex.apps.my-app.assets.read"]);
    }
}
