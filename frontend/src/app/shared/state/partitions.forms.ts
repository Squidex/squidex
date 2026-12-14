/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { computed } from '@angular/core';
import { applyEach, maxLength, required } from '@angular/forms/signals';
import { SignalForm, SignalValidators } from '@app/framework';
import { AddAppPartitionDto, AppPartitionDimensionDto, AppPartitionDto, AppPartitionValueDto, UpdateAppPartitionDto } from '../model';

const KEY_PATTERN = '[a-zA-Z0-9]+(\-[a-zA-Z0-9]+)*';

export type AddAppPartitionFormModel = { key: string; name: string };

export function addAppPartitionForm() {
    return new AddAppPartitionForm();
}

export class AddAppPartitionForm extends SignalForm<AddAppPartitionFormModel, AddAppPartitionDto> {
    public readonly hasNoKey = computed(() => {
        return !this.model().key;
    });

    constructor() {
        super({ key: '', name: '' }, path => {
            maxLength(path.key, 40);
            maxLength(path.name, 100);
            SignalValidators.patternWithMessage(path.key, KEY_PATTERN, 'i18n:appPartitions.keyValidationMessage');
            required(path.key);
        });
    }

    protected transformSubmit(value: AddAppPartitionFormModel) {
        return new AddAppPartitionDto({ key: value.key, name: value.name || undefined });
    }
}

export type EditAppPartitionValueFormModel = { key: string; name: string; fallback: string[] };

export type EditAppPartitionDimensionFormModel = { key: string; name: string; isLanguage: boolean; values: EditAppPartitionValueFormModel[] };

export type EditAppPartitionFormModel = { name: string; dimensions: EditAppPartitionDimensionFormModel[] };

export function editAppPartitionForm() {
    return new EditAppPartitionForm();
}

export class EditAppPartitionForm extends SignalForm<EditAppPartitionFormModel, UpdateAppPartitionDto, AppPartitionDto> {
    public readonly hasLanguage = computed(() => {
        return this.model().dimensions.some(x => x.isLanguage);
    });

    constructor() {
        super({ name: '', dimensions: [] }, path => {
            maxLength(path.name, 100);
        });
    }

    public addLanguageDimension() {
        if (this.hasLanguage()) {
            return;
        }

        this.model.update(x => ({ ...x, dimensions: [{ key: 'language', name: '', isLanguage: true, values: [] }, ...x.dimensions] }));
    }

    public setDimension(index: number, dimension: EditAppPartitionDimensionFormModel) {
        this.model.update(x => {
            // An index after the last dimension adds the dimension.
            const dimensions = index >= x.dimensions.length ? [...x.dimensions, dimension] : x.dimensions.map((d, i) => i === index ? dimension : d);

            return { ...x, dimensions };
        });
    }

    public removeDimension(index: number) {
        this.model.update(x => ({ ...x, dimensions: x.dimensions.filter((_, i) => i !== index) }));
    }

    public moveDimension(from: number, to: number) {
        this.model.update(x => ({ ...x, dimensions: moved(x.dimensions, from, to) }));
    }

    protected transformLoad(value: Partial<AppPartitionDto>): EditAppPartitionFormModel {
        return {
            name: value.name || '',
            dimensions: (value.dimensions || []).map(d => ({
                key: d.key,
                name: d.name || '',
                isLanguage: d.isLanguage,
                values: (d.values || []).map(v => ({ key: v.key, name: v.name || '', fallback: [...(v.fallback || [])] })),
            })),
        };
    }

    protected transformSubmit(value: EditAppPartitionFormModel) {
        return new UpdateAppPartitionDto({
            name: value.name || undefined,
            dimensions: value.dimensions.map(d =>
                new AppPartitionDimensionDto({
                    key: d.key,
                    name: d.name || undefined,
                    isLanguage: d.isLanguage,
                    values: d.isLanguage ? [] : d.values.map(v => new AppPartitionValueDto({ key: v.key, name: v.name || undefined, fallback: v.fallback })),
                })),
        });
    }
}

export function editAppPartitionDimensionForm() {
    return new EditAppPartitionDimensionForm();
}

export class EditAppPartitionDimensionForm extends SignalForm<EditAppPartitionDimensionFormModel, EditAppPartitionDimensionFormModel> {
    public readonly hasNoValues = computed(() => {
        const model = this.model();

        return !model.isLanguage && model.values.length === 0;
    });

    constructor() {
        super({ key: '', name: '', isLanguage: false, values: [] }, path => {
            maxLength(path.key, 40);
            maxLength(path.name, 100);
            SignalValidators.patternWithMessage(path.key, KEY_PATTERN, 'i18n:appPartitions.keyValidationMessage');
            required(path.key);

            applyEach(path.values, value => {
                maxLength(value.key, 40);
                maxLength(value.name, 100);
                SignalValidators.patternWithMessage(value.key, KEY_PATTERN, 'i18n:appPartitions.keyValidationMessage');
                required(value.key);
            });
        });
    }

    public hasValue(key: string) {
        return this.model().values.some(x => x.key === key);
    }

    public addValue(key: string, name = '') {
        if (!key || this.hasValue(key)) {
            return false;
        }

        this.model.update(x => ({ ...x, values: [...x.values, { key, name, fallback: [] }] }));
        return true;
    }

    public removeValue(index: number) {
        this.model.update(x => {
            const removed = x.values[index]?.key;

            const values = x.values
                .filter((_, i) => i !== index)
                .map(v => ({ ...v, fallback: v.fallback.filter(f => f !== removed) }));

            return { ...x, values };
        });
    }

    public addFallback(valueIndex: number, fallback: string) {
        this.updateValue(valueIndex, v => {
            if (!fallback || fallback === v.key || v.fallback.includes(fallback)) {
                return v;
            }

            return { ...v, fallback: [...v.fallback, fallback] };
        });
    }

    public moveFallback(valueIndex: number, from: number, to: number) {
        this.updateValue(valueIndex, v => ({ ...v, fallback: moved(v.fallback, from, to) }));
    }

    public removeFallback(valueIndex: number, fallback: string) {
        this.updateValue(valueIndex, v => ({ ...v, fallback: v.fallback.filter(f => f !== fallback) }));
    }

    private updateValue(index: number, update: (value: EditAppPartitionValueFormModel) => EditAppPartitionValueFormModel) {
        this.model.update(x => ({ ...x, values: x.values.map((v, i) => i === index ? update(v) : v) }));
    }

    protected transformLoad(value: Partial<EditAppPartitionDimensionFormModel>, base: EditAppPartitionDimensionFormModel): EditAppPartitionDimensionFormModel {
        // Copy the values, so that the dialog does not change the partition before it is applied.
        return {
            key: value.key ?? base.key,
            name: value.name ?? base.name,
            isLanguage: value.isLanguage ?? base.isLanguage,
            values: (value.values ?? base.values).map(v => ({ ...v, fallback: [...v.fallback] })),
        };
    }

    protected transformSubmit(value: EditAppPartitionDimensionFormModel) {
        // Fallbacks to values that have been renamed or removed in the dialog are not valid anymore.
        const keys = new Set(value.values.map(x => x.key));

        const values = value.isLanguage ? [] : value.values.map(v => ({ ...v, fallback: v.fallback.filter(f => f !== v.key && keys.has(f)) }));

        return { ...value, values };
    }
}

function moved<T>(source: ReadonlyArray<T>, from: number, to: number) {
    if (from === to || from < 0 || to < 0 || from >= source.length || to >= source.length) {
        return source as T[];
    }

    const result = [...source];

    result.splice(to, 0, ...result.splice(from, 1));

    return result;
}
