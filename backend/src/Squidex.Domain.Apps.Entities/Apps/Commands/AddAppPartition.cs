// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Domain.Apps.Entities.Apps.Commands;

public sealed class AddAppPartition : AppCommand
{
    public string PartitionKey { get; set; }

    public string? Name { get; set; }
}
