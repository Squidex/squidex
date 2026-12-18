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

public sealed class AppPartitionDimensionDto
{
    /// <summary>
    /// The key of the dimension, which is used in the content data.
    /// </summary>
    [LocalizedRequired]
    public string Key { get; set; }

    /// <summary>
    /// The optional display name of the dimension.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// True, if the dimension is the language. Its values are the languages of the app.
    /// </summary>
    public bool IsLanguage { get; set; }

    /// <summary>
    /// The allowed values of the dimension. Not used for the language dimension.
    /// </summary>
    public AppPartitionValueDto[]? Values { get; set; }

    public static AppPartitionDimensionDto FromDomain(AppPartitionDimension dimension)
    {
        return new AppPartitionDimensionDto
        {
            Key = dimension.Key,
            Name = dimension.Name,
            IsLanguage = dimension.IsLanguage,
            Values = dimension.Values.Select(AppPartitionValueDto.FromDomain).ToArray(),
        };
    }

    public AppPartitionDimension ToDomain()
    {
        return new AppPartitionDimension(Key, Name, IsLanguage, Values?.Select(x => x?.ToDomain()!).ToReadonlyList());
    }
}
