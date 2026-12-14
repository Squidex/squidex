/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, computed, effect, input, output, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@angular/forms/signals';
import { addAppPartitionForm, ControlErrorsComponent, editAppPartitionDimensionForm, EditAppPartitionDimensionFormModel, FormErrorComponent, FormHintComponent, FormRowComponent, ModalDialogComponent, TranslatePipe } from '@app/shared';
import { PartitionValueComponent } from './partition-value.component';

@Component({
    selector: 'sqx-partition-dimension-dialog',
    styleUrls: ['./partition-dimension-dialog.component.scss'],
    templateUrl: './partition-dimension-dialog.component.html',
    imports: [
        ControlErrorsComponent,
        FormErrorComponent,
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

    protected readonly addValueForm = addAppPartitionForm();

    protected readonly dimensionForm = editAppPartitionDimensionForm();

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

    protected addValue() {
        const { key, name } = this.addValueForm.model();

        if (this.addValueForm.form().invalid()) {
            return;
        }

        // The key is validated by the form, but must also be unique within the dimension.
        if (!this.dimensionForm.addValue(key, name)) {
            this.addValueForm.setError('i18n:appPartitions.duplicateValue');
            return;
        }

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
