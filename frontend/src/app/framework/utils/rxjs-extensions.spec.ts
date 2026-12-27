/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { of, Subject, throwError } from 'rxjs';
import { switchSafe } from './rxjs-extensions';

describe('switchSafe', () => {
    it('should keep the source alive if the projected observable fails', () => {
        const source = new Subject<number>();
        const values: number[] = [];

        let isCompleted = false;
        let isFailed = false;

        source.pipe(switchSafe(x => x === 2 ? throwError(() => new Error('Failed')) : of(x)))
            .subscribe({
                next: x => values.push(x),
                error: () => isFailed = true,
                complete: () => isCompleted = true,
            });

        source.next(1);
        source.next(2);
        source.next(3);

        expect(values).toEqual([1, 3]);
        expect(isFailed).toBe(false);
        expect(isCompleted).toBe(false);
    });

    it('should keep the source alive if the projection throws', () => {
        const source = new Subject<number>();
        const values: number[] = [];

        source.pipe(switchSafe(x => {
            if (x === 2) {
                throw new Error('Failed');
            }

            return of(x);
        })).subscribe(x => values.push(x));

        source.next(1);
        source.next(2);
        source.next(3);

        expect(values).toEqual([1, 3]);
    });
});
