/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { IndexDto, IndexFieldDto } from '@app/shared/internal';
import { ResourceLinkDto } from '../model';

export function createIndex(id: number) {
    return new IndexDto({
        name: `index${id}`,
        fields: [
            new IndexFieldDto({ name: `field${id}_asc`, order: 'Ascending' }),
            new IndexFieldDto({ name: `field${id}_desc`, order: 'Descending' }),
        ],
        _links: {
            download: new ResourceLinkDto({
                method: 'GET',
                href: '/api/indexes/1',
            }),
        },
    });
}
