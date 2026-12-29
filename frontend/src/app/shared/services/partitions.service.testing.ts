/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { AppPartitionDimensionDto, AppPartitionDto, AppPartitionsDto, AppPartitionValueDto, ResourceLinkDto } from '../model';

export function createPartitions(...keys: ReadonlyArray<string>) {
    return new AppPartitionsDto({
        items: keys.map(createPartition),
        _links: {
            create: new ResourceLinkDto({ method: 'POST', href: '/partitions' }),
        },
    });
}

export function createPartition(key: string) {
    return new AppPartitionDto({
        key: `key_${key}`,
        name: `name_${key}`,
        dimensions: [
            new AppPartitionDimensionDto({
                key: 'language',
                isLanguage: true,
                values: [],
            }),
            new AppPartitionDimensionDto({
                key: `dimension_${key}`,
                name: `Dimension ${key}`,
                isLanguage: false,
                values: [
                    new AppPartitionValueDto({ key: `value_${key}`, name: `Value ${key}`, isMaster: false }),
                ],
            }),
        ],
        _links: {
            update: new ResourceLinkDto({ method: 'PUT', href: `/partitions/${key}` }),
        },
    });
}
