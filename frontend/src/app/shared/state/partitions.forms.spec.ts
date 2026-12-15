/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { TestBed } from '@angular/core/testing';
import { AppPartitionDimensionDto, AppPartitionDto, AppPartitionValueDto } from '../model';
import { AddAppPartitionForm, EditAppPartitionDimensionForm, EditAppPartitionDimensionFormModel, EditAppPartitionForm } from './partitions.forms';
import { formatPartitionKey, parsePartitionKey } from './partitions.state';

describe('AddAppPartitionForm', () => {
    it('should convert empty name to undefined', () => {
        const form = TestBed.runInInjectionContext(() => new AddAppPartitionForm());

        form.model.set({ key: 'regional', name: '' });

        const value = form.getValue()!;
        expect(value.key).toEqual('regional');
        expect(value.name).toBeUndefined();
    });

    it('should have no key initially', () => {
        const form = TestBed.runInInjectionContext(() => new AddAppPartitionForm());

        expect(form.hasNoKey()).toBe(true);
    });

    it('should be invalid if key already exists', () => {
        const form = TestBed.runInInjectionContext(() => new AddAppPartitionForm(() => ['ch', 'de']));

        form.model.set({ key: 'de', name: '' });
        expect(form.form.key().errors().map(x => x.kind)).toEqual(['duplicate']);

        form.model.set({ key: 'at', name: '' });
        expect(form.form.key().valid()).toBe(true);
    });
});

describe('EditAppPartitionForm', () => {
    it('should load partition with keys and names', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());

        const model = form.model();
        expect(model.name).toEqual('Regional');
        expect(model.dimensions.map(x => [x.key, x.name, x.isLanguage])).toEqual([['language', '', true], ['market', 'Market', false]]);
        expect(model.dimensions[0].values).toEqual([]);
        expect(model.dimensions[1].values.map(x => [x.key, x.name, x.fallback])).toEqual([['ch', 'Switzerland', []], ['de', '', ['ch']]]);
    });

    it('should convert model to update request', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());

        const value = form.getValue()!;
        expect(value.name).toEqual('Regional');
        expect(value.dimensions!.map(x => x.key)).toEqual(['language', 'market']);
        expect(value.dimensions![0].values).toEqual([]);
        expect(value.dimensions![1].values!.map(x => [x.key, x.name, x.fallback])).toEqual([['ch', 'Switzerland', []], ['de', undefined, ['ch']]]);
    });

    it('should remove language dimension', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());
        form.removeDimension(0);

        expect(form.model().dimensions.map(x => x.key)).toEqual(['market']);
        expect(form.hasLanguage()).toBe(false);
    });

    it('should add language dimension as first dimension', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());
        form.removeDimension(0);
        form.addLanguageDimension();

        expect(form.model().dimensions.map(x => [x.key, x.isLanguage])).toEqual([['language', true], ['market', false]]);
    });

    it('should not add second language dimension', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());
        form.addLanguageDimension();

        expect(form.model().dimensions.length).toEqual(2);
    });

    it('should move dimension', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());
        form.moveDimension(1, 0);

        expect(form.model().dimensions.map(x => x.key)).toEqual(['market', 'language']);
    });

    it('should replace dimension', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());
        form.setDimension(1, { key: 'product', name: '', isLanguage: false, values: [] });

        expect(form.model().dimensions.map(x => x.key)).toEqual(['language', 'product']);
    });

    it('should add dimension if index is after last dimension', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionForm());

        form.load(createPartition());
        form.setDimension(2, { key: 'product', name: '', isLanguage: false, values: [] });

        expect(form.model().dimensions.map(x => x.key)).toEqual(['language', 'market', 'product']);
    });
});

describe('EditAppPartitionDimensionForm', () => {
    it('should start without values', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(undefined);

        expect(form.model().values).toEqual([]);
        expect(form.hasNoValues()).toBe(true);
    });

    it('should not change loaded dimension', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        const dimension = createDimension();

        form.load(dimension);
        form.addFallback(0, 'at');

        expect(dimension.values[0].fallback).toEqual([]);
    });

    it('should add, move and remove fallbacks', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(createDimension());
        form.addFallback(1, 'at');
        form.addFallback(1, 'at');
        form.addFallback(1, 'de');

        expect(form.model().values[1].fallback).toEqual(['ch', 'at']);

        form.moveFallback(1, 1, 0);

        expect(form.model().values[1].fallback).toEqual(['at', 'ch']);

        form.removeFallback(1, 'at');

        expect(form.model().values[1].fallback).toEqual(['ch']);
    });

    it('should set master and remove it from other fallbacks', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(createDimension());
        form.setMaster(0, true);

        expect(form.model().values.map(x => [x.key, x.isMaster, x.fallback])).toEqual([['ch', true, []], ['de', false, []], ['at', false, []]]);

        form.setMaster(2, true);

        expect(form.model().values.map(x => x.isMaster)).toEqual([false, false, true]);
    });

    it('should not add fallbacks to master', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(createDimension());
        form.setMaster(0, true);
        form.addFallback(0, 'de');

        expect(form.model().values[0].fallback).toEqual([]);
    });

    it('should remove fallback if value is removed', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(createDimension());
        form.removeValue(0);

        expect(form.model().values.map(x => [x.key, x.fallback])).toEqual([['de', []], ['at', []]]);
    });

    it('should remove invalid fallbacks on submit', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(createDimension());
        form.model.update(x => ({ ...x, values: x.values.map(v => v.key === 'ch' ? { ...v, key: 'li' } : v) }));

        expect(form.getValue()!.values.map(x => [x.key, x.fallback])).toEqual([['li', []], ['de', []], ['at', []]]);
    });

    it('should add and remove values', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(createDimension());

        expect(form.addValue('li', 'Liechtenstein')).toBe(true);

        form.removeValue(0);

        expect(form.model().values.map(x => [x.key, x.name])).toEqual([['de', ''], ['at', ''], ['li', 'Liechtenstein']]);
    });

    it('should not add value with existing or empty key', () => {
        const form = TestBed.runInInjectionContext(() => new EditAppPartitionDimensionForm());

        form.load(createDimension());

        expect(form.addValue('ch')).toBe(false);
        expect(form.addValue('')).toBe(false);
        expect(form.model().values.length).toEqual(3);
    });
});

describe('formatPartitionKey', () => {
    it('should sort dimensions by key', () => {
        const key = formatPartitionKey({ product: 'pro', market: 'ch', language: 'de' });

        expect(key).toEqual('language=de;market=ch;product=pro');
    });

    it('should omit wildcards', () => {
        const key = formatPartitionKey({ market: null, product: 'pro' });

        expect(key).toEqual('product=pro');
    });

    it('should omit wildcard values', () => {
        const key = formatPartitionKey({ language: '*', market: 'ch' });

        expect(key).toEqual('market=ch');
    });

    it('should return wildcard if nothing is set', () => {
        const key = formatPartitionKey({});

        expect(key).toEqual('*');
    });
});

describe('parsePartitionKey', () => {
    it('should parse dimensions', () => {
        const result = parsePartitionKey('language=de;market=ch;product=pro');

        expect(result).toEqual({ language: 'de', market: 'ch', product: 'pro' });
    });

    it('should omit wildcard values', () => {
        const result = parsePartitionKey('language=*;market=ch');

        expect(result).toEqual({ market: 'ch' });
    });

    it('should parse wildcard', () => {
        const result = parsePartitionKey('*');

        expect(result).toEqual({});
    });
});

function createPartition() {
    return new AppPartitionDto({
        key: 'regional',
        name: 'Regional',
        dimensions: [
            new AppPartitionDimensionDto({ key: 'language', isLanguage: true, values: [] }),
            new AppPartitionDimensionDto({
                key: 'market',
                name: 'Market',
                isLanguage: false,
                values: [
                    new AppPartitionValueDto({ key: 'ch', name: 'Switzerland', isMaster: false }),
                    new AppPartitionValueDto({ key: 'de', fallback: ['ch'], isMaster: false }),
                ],
            }),
        ],
        _links: {},
    });
}

function createDimension(): EditAppPartitionDimensionFormModel {
    return {
        key: 'market',
        name: 'Market',
        isLanguage: false,
        values: [
            { key: 'ch', name: 'Switzerland', fallback: [], isMaster: false },
            { key: 'de', name: '', fallback: ['ch'], isMaster: false },
            { key: 'at', name: '', fallback: [], isMaster: false },
        ],
    };
}
