// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Assets;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Reflection;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Assets.Models;

public sealed class AssetFolderDto : Resource
{
    /// <summary>
    /// The ID of the asset.
    /// </summary>
    public DomainId Id { get; set; }

    /// <summary>
    /// The ID of the parent folder. Empty for files without parent.
    /// </summary>
    public DomainId ParentId { get; set; }

    /// <summary>
    /// The folder name.
    /// </summary>
    public string FolderName { get; set; }

    /// <summary>
    /// The version of the asset folder.
    /// </summary>
    public long Version { get; set; }

    public static AssetFolderDto FromDomain(AssetFolder asset, Resources resources)
    {
        var result = SimpleMapper.Map(asset, new AssetFolderDto());

        return result.CreateLinks(resources);
    }

    private AssetFolderDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        if (resources.CanUpdateAsset)
        {
            AddPutLink("update",
                ApiUrls.AssetFolders.PutAssetFolder(app, Id));

            AddPutLink("move",
                ApiUrls.AssetFolders.PutAssetFolderParent(app, Id));
        }

        if (resources.CanUpdateAsset)
        {
            AddDeleteLink("delete",
                ApiUrls.AssetFolders.DeleteAssetFolder(app, Id));
        }

        return this;
    }
}
