/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { AppLanguageDto, AppLanguagesDto } from '@app/shared/internal';
import { ResourceLinkDto } from '../model';

export function createLanguages(...codes: Array<string>): AppLanguagesDto {
    return new AppLanguagesDto({
        items: codes.map(
            (code, i) =>
                new AppLanguageDto({
                    iso2Code: code,
                    englishName: code,
                    isMaster: i === 0,
                    isOptional: i % 2 === 1,
                    fallback: codes.removed(code),
                    _links: {
                        update: new ResourceLinkDto({
                            method: 'PUT',
                            href: `/languages/${code}`,
                        }),
                    },
                }),
        ),
        _links: {
            create: new ResourceLinkDto({ method: 'POST', href: '/languages' }),
        },
    });
}
