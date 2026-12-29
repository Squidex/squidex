/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { UserDto } from '@app/shared';
import { ResourceLinkDto } from '@app/shared/model';

export function createUser(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new UserDto({
        id: `${id}`,
        email: `user${key}@domain.com`,
        displayName: `user${key}`,
        permissions: [`Permission${key}`],
        isLocked: true,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/users/${id}`,
            }),
        },
    });
}
