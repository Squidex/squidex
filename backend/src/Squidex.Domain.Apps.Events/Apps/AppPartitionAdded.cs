// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.EventSourcing;

namespace Squidex.Domain.Apps.Events.Apps;

[EventType(nameof(AppPartitionAdded))]
public sealed class AppPartitionAdded : AppEvent
{
    public string PartitionKey { get; set; }

    public string? Name { get; set; }
}
