// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

public sealed class AppPartitionsDto : Resource
{
    /// <summary>
    /// The custom partitions.
    /// </summary>
    public AppPartitionDto[] Items { get; set; }

    public static AppPartitionsDto FromDomain(App app, Resources resources)
    {
        var result = new AppPartitionsDto
        {
            Items = app.Partitions.Select(x => AppPartitionDto.FromDomain(x.Key, x.Value, resources)).ToArray(),
        };

        return result.CreateLinks(resources);
    }

    private AppPartitionsDto CreateLinks(Resources resources)
    {
        var values = new { app = resources.App };

        AddSelfLink(resources.Url<AppPartitionsController>(x => nameof(x.GetPartitions), values));

        if (resources.CanCreatePartition)
        {
            AddPostLink("create",
                resources.Url<AppPartitionsController>(x => nameof(x.PostPartition), values));
        }

        return this;
    }
}
