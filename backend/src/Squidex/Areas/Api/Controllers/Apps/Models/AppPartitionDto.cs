// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure.Validation;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

public sealed class AppPartitionDto : Resource
{
    /// <summary>
    /// The key of the partition, which is used as partitioning of the fields.
    /// </summary>
    [LocalizedRequired]
    public string Key { get; set; }

    /// <summary>
    /// The optional display name of the partition.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// The dimensions, ordered by priority. At most one dimension is the language.
    /// </summary>
    [LocalizedRequired]
    public AppPartitionDimensionDto[] Dimensions { get; set; }

    public static AppPartitionDto FromDomain(string key, AppPartition partition, Resources resources)
    {
        var result = new AppPartitionDto
        {
            Key = key,
            Name = partition.Name,
            Dimensions = partition.Dimensions.Select(AppPartitionDimensionDto.FromDomain).ToArray(),
        };

        return result.CreateLinks(resources);
    }

    private AppPartitionDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        if (resources.CanUpdatePartitions)
        {
            AddPutLink("update",
                ApiUrls.AppPartitions.PutPartition(app, Key));
        }

        if (resources.CanDeletePartition)
        {
            AddDeleteLink("delete",
                ApiUrls.AppPartitions.DeletePartition(app, Key));
        }

        return this;
    }
}
