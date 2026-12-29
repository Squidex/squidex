/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { RoleDto, RolesDto } from '@app/shared/internal';
import { ResourceLinkDto } from './../model';

export function createRoles(...ids: ReadonlyArray<number>) {
    return new RolesDto({
        items: ids.map(createRole),
        _links: {
            create: new ResourceLinkDto({ method: 'POST', href: '/roles' }),
        },
    });
}

export function createRole(id: number) {
    return new RoleDto({
        name: `name${id}`,
        numClients: id * 2,
        numContributors: id * 3,
        permissions: createPermissions(id),
        properties: createProperties(id),
        isDefaultRole: id % 2 === 0,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/roles/id${id}`,
            }),
        },
    });
}

export function createPermissions(id: number) {
    const result: string[] = [];
    result.push(`permission${id}`);
    return result;
}

export function createProperties(id: number) {
    const result = {} as Record<string, any>;
    result[`property${id}`] = true;
    return result;
}
