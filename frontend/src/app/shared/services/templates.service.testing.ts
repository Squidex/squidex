/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { TemplateDetailsDto, TemplateDto } from '@app/shared/internal';
import { ResourceLinkDto } from '../model';

export function createTemplate(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new TemplateDto({
        name: `name${key}`,
        title: `Title ${key}`,
        details: '',
        description: `Description ${key}`,
        isStarter: id % 2 === 0,
        _links: {
            self: new ResourceLinkDto({
                method: 'GET',
                href: `/templates/name${key}`,
            }),
        },
    });
}

export function createTemplateDetails(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new TemplateDetailsDto({
        details: `Details ${key}`,
        _links: {
            self: new ResourceLinkDto({
                method: 'GET',
                href: `/templates/name${id}`,
            }),
        },
    });
}
