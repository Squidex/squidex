// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Infrastructure.Translations;

namespace Squidex.Domain.Apps.Core.ValidateContent.Validators;

public sealed class NotChangedValidator(IRootField field, ContentData previousData) : IValidator
{
    public void Validate(object? value, ValidationContext context)
    {
        var previousFieldData =
            previousData.GetValueOrDefault(field.Name);

        var newFieldData =
            value as ContentFieldData;

        var partitions = context.Root.App.PartitionResolver()(field.Partitioning);

        var keys = partitions.AllKeys.ToHashSet();

        // Custom partitions have additional keys for the dimension values.
        var keysPrevious = previousFieldData?.Keys ?? Enumerable.Empty<string>();
        var keysNew = newFieldData?.Keys ?? Enumerable.Empty<string>();

        foreach (var key in keysPrevious.Concat(keysNew))
        {
            if (partitions.Contains(key))
            {
                keys.Add(key);
            }
        }

        foreach (var partition in keys)
        {
            var previousLanguageValue =
                previousFieldData?.GetValueOrDefault(partition);

            var newLanguageValue =
                newFieldData?.GetValueOrDefault(partition);

            if (!Equals(previousLanguageValue, newLanguageValue))
            {
                var path = context.Path.Enqueue(partition);

                context.AddError(T.Get("contents.validation.createOnly"), path);
            }
        }
    }
}
