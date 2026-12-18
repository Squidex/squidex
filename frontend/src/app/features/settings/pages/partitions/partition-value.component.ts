/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { CdkDrag, CdkDragHandle, CdkDropList } from '@angular/cdk/drag-drop';
import { Component, computed, input, linkedSignal, numberAttribute, signal } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { EditAppPartitionDimensionForm, FormRowComponent, TranslatePipe } from '@app/shared';

@Component({
    selector: 'sqx-partition-value',
    styleUrls: ['./partition-value.component.scss'],
    templateUrl: './partition-value.component.html',
    imports: [
        CdkDrag,
        CdkDragHandle,
        CdkDropList,
        FormField,
        FormRowComponent,
        TranslatePipe,
    ],
})
export class PartitionValueComponent {
    /** The form of the dimension that contains the value. */
    public readonly dimensionForm = input.required<EditAppPartitionDimensionForm>();

    /** The position of the value in the dimension. */
    public readonly index = input.required<number, unknown>({ transform: numberAttribute });

    /** Indicates whether the value can be changed. */
    public readonly isEditable = input.required<boolean>();

    protected readonly isEditing = signal(false);

    protected readonly value = computed(() => {
        return this.dimensionForm().model().values[this.index()];
    });

    protected readonly valueForm = computed(() => {
        return this.dimensionForm().form.values[this.index()];
    });

    protected readonly fallbacksNew = computed(() => {
        const value = this.value();

        return this.dimensionForm().model().values.filter(x => x.key !== value?.key && !x.isMaster && !value?.fallback.includes(x.key)).map(x => x.key);
    });

    protected readonly fallbackSelected = form(linkedSignal(() => this.fallbacksNew()[0] || ''));

    protected toggleEditing() {
        this.isEditing.update(x => !x);
    }

    protected remove() {
        this.dimensionForm().removeValue(this.index());
    }

    protected setMaster(isMaster: boolean) {
        this.dimensionForm().setMaster(this.index(), isMaster);
    }

    protected addFallback() {
        this.dimensionForm().addFallback(this.index(), this.fallbackSelected().value());
    }

    protected removeFallback(fallback: string) {
        this.dimensionForm().removeFallback(this.index(), fallback);
    }

    protected moveFallback(from: number, to: number) {
        this.dimensionForm().moveFallback(this.index(), from, to);
    }
}
