/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { AppDto, AppSettingsDto, AssetScriptsDto, DateTime, EditorDto, PatternDto } from '@app/shared/internal';
import { ResourceLinkDto } from '../model';

export function createApp(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new AppDto({
        id: `id${id}`,
        canAccessApi: id % 2 === 0,
        canAccessContent: id % 2 === 0,
        created: DateTime.parseISO(buildDate(id, 10)),
        createdBy: `creator${id}`,
        description: `app-description${key}`,
        label: `app-label${key}`,
        lastModified: DateTime.parseISO(buildDate(id, 20)),
        lastModifiedBy: `modifier${id}`,
        name: `app-name${key}`,
        permissions: ['Owner'],
        roleName: `Role${id}`,
        roleProperties: createProperties(id),
        teamId: `app-team${key}`,
        version: id,
        _links: {
            update: new ResourceLinkDto({ method: 'PUT', href: `apps/${id}` }),
        },
    });
}

export function createAppSettings(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new AppSettingsDto({
        editors: [1, 2, 3].map((i) => {
            const name = `editor${i}${key}`;

            return new EditorDto({ name, url: `${name}_url` });
        }),
        hideDateTimeModeButton: true,
        hideScheduler: true,
        patterns: [1, 2, 3].map((i) => {
            const name = `pattern${i}${key}`;

            return new PatternDto({
                name,
                regex: `${name}_regex`,
                message: `${name}_message`,
            });
        }),
        version: id,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `apps/${id}/settings`,
            }),
        },
    });
}

export function createAssetScripts(id: number, suffix = ''): AssetScriptsDto {
    const key = `${id}${suffix}`;

    return new AssetScriptsDto({
        query: key,
        queryPre: key,
        version: id,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `apps/${id}/assets/scripts`,
            }),
        },
    });
}

export function createProperties(id: number) {
    const result = {} as Record<string, any>;

    result[`property${id}`] = true;

    return result;
}

export function buildDate(id: number, add = 0) {
    return `${(id % 1000) + 2000 + add}-12-11T10:09:08Z`;
}
