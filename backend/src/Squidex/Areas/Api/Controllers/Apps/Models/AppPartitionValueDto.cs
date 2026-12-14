// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.Validation;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

public sealed class AppPartitionValueDto
{
    /// <summary>
    /// The key of the value, which is used in the content data.
    /// </summary>
    [LocalizedRequired]
    public string Key { get; set; }

    /// <summary>
    /// The optional display name of the value.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// The keys of other values of the same dimension, which are used when the value has no content.
    /// </summary>
    public string[]? Fallback { get; set; }

    /// <summary>
    /// Indicates whether the value is the master value, which is used after the fallbacks of the other values.
    /// </summary>
    public bool IsMaster { get; set; }

    public static AppPartitionValueDto FromDomain(AppPartitionValue value)
    {
        return new AppPartitionValueDto { Key = value.Key, Name = value.Name, Fallback = value.Fallback.ToArray(), IsMaster = value.IsMaster };
    }

    public AppPartitionValue ToDomain()
    {
        return new AppPartitionValue(Key, Name, Fallback?.ToReadonlyList(), IsMaster);
    }
}
