/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { ContentDto, DateTime, ScheduleJobDto } from '@app/shared/internal';
import { ResourceLinkDto } from './../model';

export function createContent(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new ContentDto({
        id: `id${id}`,
        created: DateTime.parseISO(buildDate(id, 10)),
        createdBy: `creator${id}`,
        data: {},
        isDeleted: false,
        lastModified: DateTime.parseISO(buildDate(id, 20)),
        lastModifiedBy: `modifier${id}`,
        newStatus: `StatusNew${id}`,
        newStatusColor: 'black',
        referenceData: {},
        referenceFields: [],
        scheduleJob: new ScheduleJobDto({
            id: '42',
            status: 'Draft',
            scheduledBy: `Scheduler${id}`,
            color: 'red',
            dueTime: DateTime.parseISO(buildDate(id, 30)),
        }),
        schemaId: key,
        schemaDisplayName: 'MySchema',
        schemaName: 'my-schema',
        status: `Status${id}`,
        statusColor: 'black',
        version: id,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/contents/id${id}`,
            }),
        },
    });
}

export function buildDate(id: number, add = 0) {
    return `${(id % 1000) + 2000 + add}-12-11T10:09:08Z`;
}
