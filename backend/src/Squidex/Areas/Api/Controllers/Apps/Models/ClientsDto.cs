// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

public sealed class ClientsDto : Resource
{
    /// <summary>
    /// The clients.
    /// </summary>
    public ClientDto[] Items { get; set; }

    public static ClientsDto FromApp(App app, Resources resources)
    {
        var result = new ClientsDto
        {
            Items = app.Clients
                .Select(x => ClientDto.FromClient(x.Key, x.Value, app, resources))
                .Select(x => x.CreateLinks(resources))
                .ToArray(),
        };

        return result.CreateLinks(resources);
    }

    private ClientsDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        AddSelfLink(ApiUrls.AppClients.GetClients(app));

        if (resources.CanCreateClient)
        {
            AddPostLink("create",
                ApiUrls.AppClients.PostClient(app));
        }

        return this;
    }
}
