/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { EventConsumerDto } from '@app/shared';
import { ResourceLinkDto } from '@app/shared/model';

export function createEventConsumer(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new EventConsumerDto({
        name: `event-consumer${id}`,
        position: `position${key}`,
        count: id,
        isStopped: true,
        isResetting: true,
        error: `failure${key}`,
        _links: {
            reset: new ResourceLinkDto({
                method: 'PUT',
                href: `/event-consumers/${id}/reset`,
            }),
        },
    });
}
