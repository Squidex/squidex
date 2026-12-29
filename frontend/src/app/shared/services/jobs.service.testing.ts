/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { DateTime, JobDto, JobLogMessageDto } from '@app/shared/internal';
import { ResourceLinkDto } from '../model';

export function createJob(id: number) {
    return new JobDto({
        id: `id${id}`,
        canDownload: false,
        description: `description${id}`,
        log: [
            new JobLogMessageDto({
                timestamp: DateTime.parseISO(buildDate(id, 30)),
                message: `log1_${id}`,
            }),
            new JobLogMessageDto({
                timestamp: DateTime.parseISO(buildDate(id, 40)),
                message: `log2_${id}`,
            }),
        ],
        started: DateTime.parseISO(buildDate(id, 10)),
        status: id % 2 === 0 ? 'Success' : ('Failed' as any),
        stopped: DateTime.parseISO(buildDate(id, 20)),
        taskName: `task${id}`,
        taskArguments: {
            [`arg${id}`]: '42',
        },
        _links: {
            download: new ResourceLinkDto({
                method: 'GET',
                href: '/api/jobs/1',
            }),
        },
    });
}

export function buildDate(id: number, add = 0) {
    return `${(id % 1000) + 2000 + add}-12-11T10:09:08Z`;
}
