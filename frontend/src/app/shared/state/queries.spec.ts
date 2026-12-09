/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { signal } from '@angular/core';
import { IMock, Mock, Times } from 'typemoq';
import { Queries, UIState } from '@app/shared/internal';

describe('Queries', () => {
    const prefix = 'schemas.my-schema';

    let uiState: IMock<UIState>;

    let queries: Queries;

    const defaultQuery = signal<string | undefined>(undefined);

    beforeEach(() => {
        uiState = Mock.ofType<UIState>();

        defaultQuery.set(undefined);

        const shared = signal({
            key1: '{ "fullText": "shared1" }',
        });

        const user = signal({
            key1: '{ "fullText": "user1" }',
        });

        const merged = signal({
            key1: '{ "fullText": "merged1" }',
            key2: 'merged2',
            key3: undefined,
        });

        uiState.setup(x => x.get('schemas.my-schema.queries', {}))
            .returns(() => merged);

        uiState.setup(x => x.getAppShared('schemas.my-schema.queries', {}))
            .returns(() => shared);

        uiState.setup(x => x.getAppUser('schemas.my-schema.queries', {}))
            .returns(() => user);

        uiState.setup(x => x.get<string | undefined>('schemas.my-schema.defaultQuery', undefined))
            .returns(() => defaultQuery);

        queries = new Queries(uiState.object, prefix);
    });

    it('should load default query', () => {
        defaultQuery.set('{ "sort": [{ "path": "data.version.iv", "order": "descending" }] }');

        expect(queries.defaultQuery()).toEqual({ sort: [{ path: 'data.version.iv', order: 'descending' }] });
    });

    it('should not load default query if not set', () => {
        expect(queries.defaultQuery()).toBeUndefined();
    });

    it('should load merged queries', () => {
        expect(queries.queries()).toEqual([
            {
                name: 'key1', query: { fullText: 'merged1' },
            }, {
                name: 'key2', query: { fullText: 'merged2' },
            }, {
                name: 'key3', query: undefined,
            },
        ]);
    });

    it('should load shared queries', () => {
        expect(queries.queriesShared()).toEqual([
            {
                name: 'key1', query: { fullText: 'shared1' },
            },
        ]);
    });

    it('should load user queries', () => {
        expect(queries.queriesUser()).toEqual([
            {
                name: 'key1', query: { fullText: 'user1' },
            },
        ]);
    });

    it('should provide key', () => {
        expect(queries.getSaveKey({})).toEqual('key3');
    });

    it('should forward add user call to state', () => {
        queries.addUser('key3', { fullText: 'text3' });

        expect(true).toBeTruthy();
        uiState.verify(x => x.setAppUser('schemas.my-schema.queries.key3', '{"fullText":"text3"}'), Times.once());
    });

    it('should forward add shared call to state', () => {
        queries.addShared('key3', { fullText: 'text3' });

        expect(true).toBeTruthy();
        uiState.verify(x => x.setAppShared('schemas.my-schema.queries.key3', '{"fullText":"text3"}'), Times.once());
    });

    it('should forward remove shared call to state', () => {
        queries.removeShared({ name: 'key3' });

        expect(true).toBeTruthy();
        uiState.verify(x => x.removeAppShared('schemas.my-schema.queries.key3'), Times.once());
    });

    it('should forward remove user call to state', () => {
        queries.removeUser({ name: 'key3' });

        expect(true).toBeTruthy();
        uiState.verify(x => x.removeAppUser('schemas.my-schema.queries.key3'), Times.once());
    });

    it('should encode dots, slashes and percent signs in key when adding query', () => {
        queries.addUser('v1.0/50%', { fullText: 'text3' });

        expect(true).toBeTruthy();
        uiState.verify(x => x.setAppUser('schemas.my-schema.queries.v1%2E0%2F50%25', '{"fullText":"text3"}'), Times.once());
    });

    it('should encode dots, slashes and percent signs in key when removing query', () => {
        queries.removeShared({ name: 'v1.0/50%' });

        expect(true).toBeTruthy();
        uiState.verify(x => x.removeAppShared('schemas.my-schema.queries.v1%2E0%2F50%25'), Times.once());
    });

    it('should decode name of encoded keys', () => {
        const encoded = signal({
            'v1%2E0%2F50%25': '{ "fullText": "encoded" }',
            'Legacy 50% name': 'legacy',
        });

        uiState.setup(x => x.getAppUser('schemas.other.queries', {}))
            .returns(() => encoded);

        const otherQueries = new Queries(uiState.object, 'schemas.other');

        expect(otherQueries.queriesUser()).toEqual([
            {
                name: 'Legacy 50% name', query: { fullText: 'legacy' },
            }, {
                name: 'v1.0/50%', query: { fullText: 'encoded' },
            },
        ]);
    });
});
