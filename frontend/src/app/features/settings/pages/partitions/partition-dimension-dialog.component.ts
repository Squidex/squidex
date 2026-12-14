/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, computed, effect, ElementRef, input, output, untracked, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@angular/forms/signals';
import { addAppPartitionForm, ControlErrorsComponent, editAppPartitionDimensionForm, EditAppPartitionDimensionFormModel, FormHintComponent, FormRowComponent, ModalDialogComponent, TranslatePipe } from '@app/shared';
import { PartitionValueComponent } from './partition-value.component';

@Component({
    selector: 'sqx-partition-dimension-dialog',
    styleUrls: ['./partition-dimension-dialog.component.scss'],
    templateUrl: './partition-dimension-dialog.component.html',
    imports: [
        ControlErrorsComponent,
        FormField,
        FormHintComponent,
        FormRowComponent,
        FormsModule,
        ModalDialogComponent,
        PartitionValueComponent,
        TranslatePipe,
    ],
})
export class PartitionDimensionDialogComponent {
    /** The dimension to edit, or undefined to create a new dimension. */
    public readonly dimension = input<EditAppPartitionDimensionFormModel>();

    /** Indicates whether the dimension can be changed. */
    public readonly isEditable = input.required<boolean>();

    /** Emits the changed dimension. */
    public readonly apply = output<EditAppPartitionDimensionFormModel>();

    /** Emits when the dialog is closed. */
    public readonly dialogClose = output();

    protected readonly keyInput = viewChild<ElementRef<HTMLInputElement>>('keyInput');

    protected readonly dimensionForm = editAppPartitionDimensionForm();

    protected readonly addValueForm = addAppPartitionForm(() => this.dimensionForm.model().values.map(x => x.key));

    protected readonly isNew = computed(() => {
        return !this.dimension();
    });

    constructor() {
        effect(() => {
            const dimension = this.dimension();

            untracked(() => {
                this.dimensionForm.load(dimension);
                this.dimensionForm.setEnabled(this.isEditable());
            });
        });
    }

    protected async addValue() {
        const isAdded = await this.addValueForm.submit(value => {
            return Promise.resolve(this.dimensionForm.addValue(value.key, value.name));
        }, { resetAfterSubmit: true });

        // The input is disabled while the form is submitted and cannot be focused before.
        if (isAdded) {
            this.keyInput()?.nativeElement.focus();
        }
    }

    protected cancelValue() {
        this.addValueForm.reset();
    }

    protected save() {
        if (!this.isEditable()) {
            return;
        }

        this.dimensionForm.submit(value => {
            this.apply.emit(value);

            return Promise.resolve(true);
        });
    }
}
