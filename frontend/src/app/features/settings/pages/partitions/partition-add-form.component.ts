/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@angular/forms/signals';
import { addAppPartitionForm, ControlErrorsComponent, FormHintComponent, PartitionsState, TranslatePipe } from '@app/shared';

@Component({
    selector: 'sqx-partition-add-form',
    styleUrls: ['./partition-add-form.component.scss'],
    templateUrl: './partition-add-form.component.html',
    imports: [
        ControlErrorsComponent,
        FormField,
        FormHintComponent,
        FormsModule,
        TranslatePipe,
    ],
})
export class PartitionAddFormComponent {
    private readonly partitionsState = inject(PartitionsState);

    protected readonly addForm = addAppPartitionForm();

    protected add() {
        this.addForm.submit(value => {
            return this.partitionsState.add(value);
        }, { resetAfterSubmit: true });
    }

    protected cancel() {
        this.addForm.reset();
    }
}
