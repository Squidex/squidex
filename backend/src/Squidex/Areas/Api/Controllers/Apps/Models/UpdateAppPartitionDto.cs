// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Infrastructure.Collections;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

[OpenApiRequest]
public sealed class UpdateAppPartitionDto
{
    /// <summary>
    /// The optional display name of the partition.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// The dimensions, ordered by priority. At most one dimension can be the language.
    /// </summary>
    public AppPartitionDimensionDto[]? Dimensions { get; set; }

    public UpdateAppPartition ToCommand(string key)
    {
        return new UpdateAppPartition
        {
            PartitionKey = key,
            Name = Name,
            Dimensions = Dimensions?.Select(x => x?.ToDomain()!).ToReadonlyList(),
        };
    }
}
