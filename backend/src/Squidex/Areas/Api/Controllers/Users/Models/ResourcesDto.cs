// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Users.Models;

public sealed class ResourcesDto : Resource
{
    public static ResourcesDto FromDomain(Resources resources)
    {
        var result = new ResourcesDto();

        result.AddGetLink("ping",
            ApiUrls.Ping.GetPing());

        if (resources.CanReadEvents)
        {
            result.AddGetLink("admin/events",
                ApiUrls.EventConsumers.GetEventConsumers());
        }

        if (resources.CanRestoreBackup)
        {
            result.AddGetLink("admin/restore",
                ApiUrls.Restore.GetRestoreJob());
        }

        if (resources.CanReadUsers)
        {
            result.AddGetLink("admin/users",
                ApiUrls.UserManagement.GetUsers());
        }

        result.AddGetLink("languages",
            ApiUrls.Languages.GetLanguages());

        return result;
    }
}
