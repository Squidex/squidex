/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { inject } from '@angular/core';
import { of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { PartitionsState } from '@app/shared/internal';

export const loadPartitionsGuard = () => {
    const partitionsState = inject(PartitionsState);

    // The partitions are optional, so navigation must not fail when they cannot be loaded.
    return partitionsState.load().pipe(map(_ => true), catchError(() => of(true)));
};
