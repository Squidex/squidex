// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Domain.Apps.Core.ValidateContent.Validators;

public sealed class PartitionValidator(CustomPartitioning partitioning, IValidator valueValidator, bool isPartial) : IValidator
{
    public void Validate(object? value, ValidationContext context)
    {
        var values = value as IReadOnlyDictionary<string, JsonValue>;

        // A value for all dimensions also covers the required languages.
        var hasWildcard = values != null && values.TryGetValue(PartitionKey.Wildcard, out var wildcard) && wildcard != default;

        var partitions = new Dictionary<string, (bool IsOptional, IValidator Validator)>();

        foreach (var key in partitioning.AllKeys)
        {
            partitions[key] = (hasWildcard || partitioning.IsOptional(key), valueValidator);
        }

        if (values != null)
        {
            foreach (var key in values.Keys)
            {
                // Unknown keys are not added, so that the object validator reports them.
                if (!partitions.ContainsKey(key) && partitioning.Contains(key))
                {
                    partitions[key] = (true, valueValidator);
                }
            }
        }

        new ObjectValidator<JsonValue>(partitions, isPartial, partitioning.ToString()).Validate(value, context);
    }
}
