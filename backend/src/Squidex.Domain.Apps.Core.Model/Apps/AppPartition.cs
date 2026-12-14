// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Collections;

#pragma warning disable SA1313 // Parameter names should begin with lower-case letter

namespace Squidex.Domain.Apps.Core.Apps;

public sealed record AppPartition(string? Name, ReadonlyList<AppPartitionDimension> Dimensions)
{
    public ReadonlyList<AppPartitionDimension> Dimensions { get; init; } = Dimensions ?? [];
}
