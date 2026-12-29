/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { ContributorDto, ContributorsDto } from '@app/shared/internal';
import { ContributorsMetadataDto, ResourceLinkDto } from '../model';

export function createContributors(...ids: ReadonlyArray<number>) {
    return new ContributorsDto({
        items: ids.map(createContributor),
        maxContributors: ids.length * 13,
        _links: {
            create: new ResourceLinkDto({
                method: 'POST',
                href: '/contributors',
            }),
        },
        _meta: new ContributorsMetadataDto({
            isInvited: 'true',
        }),
    });
}

export function createContributor(id: number) {
    return new ContributorDto({
        contributorId: `id${id}`,
        contributorName: `name${id}`,
        contributorEmail: `mail${id}@squidex.io`,
        role: id % 2 === 0 ? 'Owner' : 'Developer',
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/contributors/id${id}`,
            }),
        },
    });
}
