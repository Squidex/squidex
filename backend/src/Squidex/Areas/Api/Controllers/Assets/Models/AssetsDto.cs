// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Entities.Assets;
using Squidex.Infrastructure;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Assets.Models;

public sealed class AssetsDto : Resource
{
    /// <summary>
    /// The total number of assets.
    /// </summary>
    public long Total { get; set; }

    /// <summary>
    /// The assets.
    /// </summary>
    public AssetDto[] Items { get; set; }

    public static AssetsDto FromDomain(IResultList<EnrichedAsset> assets, Resources resources)
    {
        var result = new AssetsDto
        {
            Total = assets.Total,
            Items = assets.Select(x => AssetDto.FromDomain(x, resources)).ToArray(),
        };

        return result.CreateLinks(resources);
    }

    private AssetsDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        AddSelfLink(ApiUrls.Assets.GetAssets(app));

        if (resources.CanCreateAsset)
        {
            AddPostLink("create",
                ApiUrls.Assets.PostAsset(app));
        }

        if (resources.CanUpdateAsset)
        {
            AddPutLink("tags/rename",
                ApiUrls.Assets.PutTag(app, "tag"));
        }

        AddGetLink("tags",
            ApiUrls.Assets.GetTags(app));

        return this;
    }
}
