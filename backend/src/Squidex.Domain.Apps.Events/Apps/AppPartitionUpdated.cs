// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.EventSourcing;

namespace Squidex.Domain.Apps.Events.Apps;

[EventType(nameof(AppPartitionUpdated))]
public sealed class AppPartitionUpdated : AppEvent
{
    public string PartitionKey { get; set; }

    public string? Name { get; set; }

    public ReadonlyList<AppPartitionDimension>? Dimensions { get; set; }
}
