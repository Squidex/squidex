/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { AuthSchemeResponseDto, DateTime, TeamDto } from '@app/shared/internal';
import { AuthSchemeDto, ResourceLinkDto } from '../model';

export function createTeam(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new TeamDto({
        id: `id${id}`,
        name: `team-name${key}`,
        created: DateTime.parseISO(buildDate(id, 10)),
        createdBy: `creator${id}`,
        lastModified: DateTime.parseISO(buildDate(id, 20)),
        lastModifiedBy: `modifier${id}`,
        roleName: `Role${id}`,
        version: id,
        _links: {
            update: new ResourceLinkDto({ method: 'PUT', href: `teams/${id}` }),
        },
    });
}

export function createTeamAuth(id: number) {
    return new AuthSchemeResponseDto({
        scheme: new AuthSchemeDto({
            displayName: 'Auth',
            domain: 'squidex.io',
            clientId: 'client-id',
            clientSecret: 'client-secret',
            authority: 'squidex.io/authority',
        }),
        isVerified: false,
        verificationRecordName: '_squidex.squidex.io',
        verificationRecordValue: `squidex-team=${id}`,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `teams/${id}/auth`,
            }),
            verify: new ResourceLinkDto({
                method: 'POST',
                href: `teams/${id}/auth/verify`,
            }),
        },
    });
}

export function buildDate(id: number, add = 0) {
    return `${(id % 1000) + 2000 + add}-12-11T10:09:08Z`;
}
