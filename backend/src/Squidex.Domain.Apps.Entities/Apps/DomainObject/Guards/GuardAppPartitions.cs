// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Translations;
using Squidex.Infrastructure.Validation;

namespace Squidex.Domain.Apps.Entities.Apps.DomainObject.Guards;

public static class GuardAppPartitions
{
    private static readonly HashSet<string> ReservedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Partitioning.Invariant.Key,
        Partitioning.Language.Key,
    };

    public static void CanAdd(AddAppPartition command, App app)
    {
        Guard.NotNull(command);

        Validate.It(e =>
        {
            var key = command.PartitionKey;
            if (string.IsNullOrWhiteSpace(key))
            {
                e(Not.Defined(nameof(command.PartitionKey)), nameof(command.PartitionKey));
            }
            else if (!key.IsPropertyName())
            {
                e(Not.Valid(nameof(command.PartitionKey)), nameof(command.PartitionKey));
            }
            else if (ReservedKeys.Contains(key))
            {
                e(T.Get("apps.partitions.reservedKey", new { key }), nameof(command.PartitionKey));
            }
            else if (app.Partitions.Keys.Contains(key, StringComparer.OrdinalIgnoreCase))
            {
                e(T.Get("apps.partitions.duplicateKey", new { key }), nameof(command.PartitionKey));
            }
        });
    }

    public static void CanUpdate(UpdateAppPartition command, App app)
    {
        Guard.NotNull(command);

        CheckPartitionExists(app, command.PartitionKey);

        Validate.It(e =>
        {
            var dimensions = command.Dimensions;

            // Dimensions are optional, if only the name is changed.
            if (dimensions == null)
            {
                return;
            }

            var dimensionsPath = nameof(command.Dimensions);

            if (dimensions.Count == 0)
            {
                e(Not.Defined(nameof(command.Dimensions)), dimensionsPath);
                return;
            }

            // The language dimension is optional, but there cannot be more than one.
            if (dimensions.Count(x => x?.IsLanguage == true) > 1)
            {
                e(T.Get("apps.partitions.multipleLanguageDimensions"), dimensionsPath);
            }

            var dimensionKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            dimensions.Foreach((dimension, index) =>
            {
                var dimensionPrefix = $"{dimensionsPath}[{index}]";

                if (dimension == null)
                {
                    e(Not.Defined("Dimension"), dimensionPrefix);
                    return;
                }

                ValidateDimension(dimension, dimensionPrefix, dimensionKeys, e);
            });
        });
    }

    public static Task CanDelete(DeleteAppPartition command, App app, IAppProvider appProvider, CancellationToken ct)
    {
        Guard.NotNull(command);

        CheckPartitionExists(app, command.PartitionKey);

        return Validate.It(async e =>
        {
            var schemas = await appProvider.GetSchemasAsync(app.Id, ct);

            // The values of the fields could not be saved anymore without the partition.
            foreach (var schema in schemas.Where(x => UsesPartition(x, command.PartitionKey)))
            {
                e(T.Get("apps.partitions.usedBySchema", new { schema = schema.Name }), nameof(command.PartitionKey));
            }
        });
    }

    private static bool UsesPartition(Schema schema, string key)
    {
        return schema.Fields.Any(x => string.Equals(x.Partitioning.Key, key, StringComparison.OrdinalIgnoreCase));
    }

    private static void CheckPartitionExists(App app, string? key)
    {
        // The partitions are updated by the exact key, therefore the casing must match.
        if (key == null || !app.Partitions.ContainsKey(key))
        {
            throw new DomainObjectNotFoundException(key ?? string.Empty);
        }
    }

    private static void ValidateDimension(AppPartitionDimension dimension, string prefix, HashSet<string> keys, AddValidation e)
    {
        var keyPath = $"{prefix}.{nameof(dimension.Key)}";

        if (!dimension.Key.IsPropertyName())
        {
            e(Not.Valid(nameof(dimension.Key)), keyPath);
        }
        else if (!keys.Add(dimension.Key))
        {
            e(T.Get("apps.partitions.duplicateKey", new { key = dimension.Key }), keyPath);
        }

        // The values of the language dimension are the languages of the app.
        if (dimension.IsLanguage)
        {
            return;
        }

        var valuesPath = $"{prefix}.{nameof(dimension.Values)}";

        if (dimension.Values.Count == 0)
        {
            e(Not.Defined(nameof(dimension.Values)), valuesPath);
            return;
        }

        var valueKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var valueMaster = false;

        dimension.Values.Foreach((value, index) =>
        {
            var valuePath = $"{valuesPath}[{index}]";

            if (value == null)
            {
                e(Not.Defined("Value"), valuePath);
                return;
            }

            var valueKeyPath = $"{valuePath}.{nameof(value.Key)}";

            if (!value.Key.IsPropertyName())
            {
                e(Not.Valid(nameof(value.Key)), valueKeyPath);
            }
            else if (!valueKeys.Add(value.Key))
            {
                e(T.Get("apps.partitions.duplicateKey", new { key = value.Key }), valueKeyPath);
            }

            var fallbackPath = $"{valuePath}.{nameof(value.Fallback)}";

            if (value.IsMaster)
            {
                if (valueMaster)
                {
                    e(T.Get("apps.partitions.multipleMasterValues"), $"{valuePath}.{nameof(value.IsMaster)}");
                }

                if (value.Fallback.Count > 0)
                {
                    e(T.Get("apps.partitions.masterValueNoFallbacks"), fallbackPath);
                }

                valueMaster = true;
            }

            foreach (var fallback in value.Fallback)
            {
                if (fallback == value.Key)
                {
                    e(T.Get("apps.partitions.fallbackSelf"), fallbackPath);
                }
                else if (!dimension.HasValue(fallback))
                {
                    e(T.Get("apps.partitions.fallbackNotFound", new { fallback }), fallbackPath);
                }
            }
        });
    }
}
