/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { DateTime, ScriptLogDto, ScriptLogEntryDto } from '@app/shared/internal';

export function createScriptLog(id: number) {
    return new ScriptLogDto({
        id: `id${id}`,
        name: `contents/schema${id}/create`,
        timestamp: DateTime.parseISO(`${2017 + id}-12-12T10:10:00Z`),
        entries: [
            new ScriptLogEntryDto({
                timestamp: DateTime.parseISO(`${2017 + id}-12-12T10:10:01Z`),
                level: 'log',
                message: `Message${id}`,
            }),
        ],
        totalEntries: id,
    });
}
