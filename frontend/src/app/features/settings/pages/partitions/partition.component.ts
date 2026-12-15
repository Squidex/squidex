/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { CdkDrag, CdkDragHandle, CdkDropList } from '@angular/cdk/drag-drop';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@angular/forms/signals';
import { AppPartitionDto, ConfirmClickDirective, dialog, EditAppPartitionDimensionFormModel, editAppPartitionForm, FormRowComponent, ModalDirective, PartitionsState, TranslatePipe, Types } from '@app/shared';
import { PartitionDimensionDialogComponent } from './partition-dimension-dialog.component';

@Component({
    selector: 'sqx-partition',
    styleUrls: ['./partition.component.scss'],
    templateUrl: './partition.component.html',
    imports: [
        CdkDrag,
        CdkDragHandle,
        CdkDropList,
        ConfirmClickDirective,
        FormField,
        FormRowComponent,
        FormsModule,
        ModalDirective,
        PartitionDimensionDialogComponent,
        TranslatePipe,
    ],
})
export class PartitionComponent {
    private readonly partitionsState = inject(PartitionsState);

    /** The partition to show and edit. */
    public readonly partition = input.required<AppPartitionDto>();

    protected readonly editForm = editAppPartitionForm();

    protected readonly dimensionDialog = dialog();

    protected readonly dimensionIndex = signal(0);

    protected readonly isEditing = signal(false);

    protected readonly isEditable = computed(() => {
        return this.partition().canUpdate;
    });

    protected readonly partitionToEdit = computed(() => {
        return this.partition();
    }, { equal: (lhs, rhs) => Types.equals(lhs.toJSON(), rhs.toJSON()) });

    protected readonly dimensionsSummary = computed(() => {
        return this.partition().dimensions.map(x => x.name || x.key).join(', ');
    });

    constructor() {
        effect(() => {
            this.editForm.load(this.partitionToEdit());
            this.editForm.setEnabled(this.isEditable());
        });
    }

    protected valuesSummary(dimension: EditAppPartitionDimensionFormModel) {
        return dimension.values.map(x => x.key).filter(x => !!x).join(', ');
    }

    protected editDimension(index: number) {
        this.dimensionIndex.set(index);
        this.dimensionDialog.show();
    }

    protected applyDimension(dimension: EditAppPartitionDimensionFormModel) {
        this.editForm.setDimension(this.dimensionIndex(), dimension);
        this.dimensionDialog.hide();
    }

    protected toggleEditing() {
        this.isEditing.update(x => !x);
    }

    protected delete() {
        this.partitionsState.delete(this.partition());
    }

    protected save() {
        if (!this.isEditable()) {
            return;
        }

        this.editForm.submit(value => {
            return this.partitionsState.update(this.partition(), value);
        });
    }
}
