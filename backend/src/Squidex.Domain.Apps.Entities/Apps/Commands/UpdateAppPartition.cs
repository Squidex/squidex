// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure.Collections;

namespace Squidex.Domain.Apps.Entities.Apps.Commands;

public sealed class UpdateAppPartition : AppCommand
{
    public string PartitionKey { get; set; }

    public string? Name { get; set; }

    public ReadonlyList<AppPartitionDimension>? Dimensions { get; set; }
}
