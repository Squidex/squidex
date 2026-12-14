// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Collections;

#pragma warning disable SA1313 // Parameter names should begin with lower-case letter

namespace Squidex.Domain.Apps.Core.Apps;

public sealed record AppPartitionValue(string Key, string? Name = null, ReadonlyList<string>? Fallback = null, bool IsMaster = false)
{
    public ReadonlyList<string> Fallback { get; } = Fallback ?? [];
}
