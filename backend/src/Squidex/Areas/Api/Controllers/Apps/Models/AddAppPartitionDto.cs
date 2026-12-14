// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Infrastructure.Validation;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

[OpenApiRequest]
public sealed class AddAppPartitionDto
{
    /// <summary>
    /// The key of the partition, which is used as partitioning of the fields. Cannot be changed later.
    /// </summary>
    [LocalizedRequired]
    public string Key { get; set; }

    /// <summary>
    /// The optional display name of the partition.
    /// </summary>
    public string? Name { get; set; }

    public AddAppPartition ToCommand()
    {
        return new AddAppPartition { PartitionKey = Key, Name = Name };
    }
}
