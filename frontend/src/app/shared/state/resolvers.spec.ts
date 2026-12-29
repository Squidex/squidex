/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { TestBed } from '@angular/core/testing';
import { firstValueFrom, of, throwError } from 'rxjs';
import { IMock, Mock, Times } from 'typemoq';
import { UIOptions } from '@app/framework';
import { createService } from '@app/framework/testing';
import { ContentsService } from '../services/contents.service';
import { createContent } from '../services/contents.service.testing';
import { TestValues } from './_test-helpers';
import { AppsState } from './apps.state';
import { ResolveContents } from './resolvers';

describe('ResolveContents', () => {
    const { app, appsState } = TestValues;

    const uiOptions = new UIOptions({
        referencesDropdownItemCount: 100,
    });

    let contentsService: IMock<ContentsService>;
    let contentsResolver: ResolveContents;

    const contents = [
        createContent(1),
        createContent(2),
        createContent(3),
        createContent(4),
    ];

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [{ provide: UIOptions, useValue: uiOptions }] });
        TestBed.runInInjectionContext(() => {
            contentsService = Mock.ofType<ContentsService>();
            contentsResolver = createService(ResolveContents, [
                { provide: AppsState, useValue: appsState.object },
                { provide: ContentsService, useValue: contentsService.object },
            ]);
        });
    });

    it('should not resolve contents immediately', async () => {
        const ids = ['id1', 'id2'];

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => of({ items: [contents[0], contents[1]] } as any));

        const promise = firstValueFrom(contentsResolver.resolveMany(ids));
        const result = await Promise.race([
          promise.then(() => 'resolved'),
          new Promise(resolve => setTimeout(() => resolve('pending'), 1)),
        ]);

        expect(result).toBe('pending');
    });

    it('should resolve content from one request after delay', async () => {
        const ids = ['id1', 'id2'];

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => of({ items: [contents[0], contents[1]] } as any));

        const result = await firstValueFrom(contentsResolver.resolveMany(ids));

        expect(result.items).toEqual([
            contents[0],
            contents[1],
        ]);
    });

    it('should resolve content if not found', async () => {
        const ids = ['id1', 'id2'];

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => of({ items: [contents[0]] } as any));

        const result = await firstValueFrom(contentsResolver.resolveMany(ids));

        expect(result.items).toEqual([
            contents[0],
        ]);
    });

    it('should resolve errors', () => {
        const ids = ['id1', 'id2'];

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => throwError(() => new Error('error')));

        return expect(firstValueFrom(contentsResolver.resolveMany(ids))).rejects.toThrow();
    });

    it('should not cache errors', async () => {
        const ids = ['id1', 'id2'];

        let calls = 0;

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => {
                calls++;
                return calls === 1 ? throwError(() => new Error('error')) : of({ items: [contents[0], contents[1]] } as any);
            });

        await expect(firstValueFrom(contentsResolver.resolveMany(ids))).rejects.toThrow();

        const result = await firstValueFrom(contentsResolver.resolveMany(ids));

        expect(result.items).toEqual([
            contents[0],
            contents[1],
        ]);
        contentsService.verify(x => x.getAllContents(app, { ids }), Times.exactly(2));
    });

    it('should batch results', async () => {
        const ids1 = ['id1', 'id2'];
        const ids2 = ['id2', 'id3'];

        const ids = ['id1', 'id2', 'id3'];

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => of({ items: [contents[0], contents[1], contents[2]] } as any));

        const result1Promise = firstValueFrom(contentsResolver.resolveMany(ids1));
        const result2Promise = firstValueFrom(contentsResolver.resolveMany(ids2));

        const [result1, result2] = await Promise.all([result1Promise, result2Promise]);

        expect(result1.items).toEqual([
            contents[0],
            contents[1],
        ]);

        expect(result2.items).toEqual([
            contents[1],
            contents[2],
        ]);
        contentsService.verify(x => x.getAllContents(app, { ids }), Times.once());
    });

    it('should cache results for parallel requests', async () => {
        const ids = ['id1', 'id2'];

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => of({ items: [contents[0], contents[1]] } as any));

        const result1Promise = firstValueFrom(contentsResolver.resolveMany(ids));
        const result2Promise = firstValueFrom(contentsResolver.resolveMany(ids));

        const [result1, result2] = await Promise.all([result1Promise, result2Promise]);

        expect(result1.items).toEqual([
            contents[0],
            contents[1],
        ]);

        expect(result2.items).toEqual([
            contents[0],
            contents[1],
        ]);
        contentsService.verify(x => x.getAllContents(app, { ids }), Times.once());
    });

    it('should cache results', async () => {
        const ids = ['id1', 'id2'];

        contentsService.setup(x => x.getAllContents(app, { ids }))
            .returns(() => of({ items: [contents[0], contents[1]] } as any));

        const result1 = await firstValueFrom(contentsResolver.resolveMany(ids));
        const result2 = await firstValueFrom(contentsResolver.resolveMany(ids));

        expect(result1.items).toEqual([
            contents[0],
            contents[1],
        ]);

        expect(result2.items).toEqual([
            contents[0],
            contents[1],
        ]);
        contentsService.verify(x => x.getAllContents(app, { ids }), Times.once());
    });

    it('should resolve all contents', async () => {
        const schema = 'schema1';

        contentsService.setup(x => x.getContents(app, schema, { take: 100 }))
            .returns(() => of({ items: [contents[0]] } as any));

        const result = await firstValueFrom(contentsResolver.resolveAll('schema1'));

        expect(result.items).toEqual([
            contents[0],
        ]);
    });

    it('should cache all contents for parallel requests', async () => {
        const schema = 'schema1';

        contentsService.setup(x => x.getContents(app, schema, { take: 100 }))
            .returns(() => of({ items: [contents[0]] } as any));

        const result1Promise = await firstValueFrom(contentsResolver.resolveAll('schema1'));
        const result2Promise = await firstValueFrom(contentsResolver.resolveAll('schema1'));

        const [result1, result2] = await Promise.all([result1Promise, result2Promise]);

        expect(result1.items).toEqual([
            contents[0],
        ]);

        expect(result2.items).toEqual([
            contents[0],
        ]);
    });

    it('should not cache errors when resolving all contents', async () => {
        const schema = 'schema1';

        let calls = 0;

        contentsService.setup(x => x.getContents(app, schema, { take: 100 }))
            .returns(() => {
                calls++;
                return calls === 1 ? throwError(() => new Error('error')) : of({ items: [contents[0]] } as any);
            });

        await expect(firstValueFrom(contentsResolver.resolveAll(schema))).rejects.toThrow();

        const result = await firstValueFrom(contentsResolver.resolveAll(schema));

        expect(result.items).toEqual([
            contents[0],
        ]);
        contentsService.verify(x => x.getContents(app, schema, { take: 100 }), Times.exactly(2));
    });

    it('should cache all contents', async () => {
        const schema = 'schema1';

        contentsService.setup(x => x.getContents(app, schema, { take: 100 }))
            .returns(() => of({ items: [contents[0]] } as any));

        const result1 = await firstValueFrom(contentsResolver.resolveAll('schema1'));
        const result2 = await firstValueFrom(contentsResolver.resolveAll('schema1'));

        expect(result1.items).toEqual([
            contents[0],
        ]);

        expect(result2.items).toEqual([
            contents[0],
        ]);
    });
});
