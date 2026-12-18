// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure.Reflection;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

public sealed class ClientDto : Resource
{
    /// <summary>
    /// The client id.
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// The client secret. Empty, if the client has more permissions than the current user.
    /// </summary>
    public string Secret { get; set; }

    /// <summary>
    /// The client name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The role of the client.
    /// </summary>
    public string? Role { get; set; }

    /// <summary>
    /// The number of allowed api calls per month for this client.
    /// </summary>
    public long ApiCallsLimit { get; set; }

    /// <summary>
    /// The number of allowed api traffic bytes per month for this client.
    /// </summary>
    public long ApiTrafficLimit { get; set; }

    /// <summary>
    /// True to allow anonymous access without an access token for this client.
    /// </summary>
    public bool AllowAnonymous { get; set; }

    public static ClientDto FromClient(string id, AppClient client, App app, Resources resources)
    {
        var result = SimpleMapper.Map(client, new ClientDto { Id = id });

        if (app.TryGetRole(client.Role, false, out var role) && !role.Permissions.All(resources.Context.UserPermissions.Allows))
        {
            result.Secret = string.Empty;
        }

        return result;
    }

    public ClientDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        if (resources.CanUpdateClient)
        {
            AddPutLink("update",
                ApiUrls.AppClients.PutClient(app, Id));

            AddPutLink("secret",
                ApiUrls.AppClients.PutClientSecret(app, Id));
        }

        if (resources.CanDeleteClient)
        {
            AddDeleteLink("delete",
                ApiUrls.AppClients.DeleteClient(app, Id));
        }

        return this;
    }
}
