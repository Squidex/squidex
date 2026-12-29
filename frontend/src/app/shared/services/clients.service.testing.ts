/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { ClientDto, ClientsDto } from '@app/shared/internal';
import { ResourceLinkDto } from '../model';

export function createClients(...ids: ReadonlyArray<number>) {
    return new ClientsDto({
        items: ids.map(createClient),
        _links: {
            create: new ResourceLinkDto({ method: 'POST', href: '/clients' }),
        },
    });
}

export function createClient(id: number) {
    return new ClientDto({
        id: `id${id}`,
        name: `Client ${id}`,
        role: `Role${id}`,
        secret: `secret${id}`,
        apiCallsLimit: id * 512,
        apiTrafficLimit: id * 5120,
        allowAnonymous: true,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/clients/id${id}`,
            }),
        },
    });
}
