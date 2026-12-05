/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@angular/forms/signals';
import { addWorkflowForm, ControlErrorsComponent, FormHintComponent, TranslatePipe, WorkflowsState } from '@app/shared';

@Component({
    selector: 'sqx-workflow-add-form',
    styleUrls: ['./workflow-add-form.component.scss'],
    templateUrl: './workflow-add-form.component.html',
    imports: [
        ControlErrorsComponent,
        FormField,
        FormHintComponent,
        FormsModule,
        TranslatePipe,
    ],
})
export class WorkflowAddFormComponent {
    private readonly workflowsState = inject(WorkflowsState);

    protected readonly addWorkflowForm = addWorkflowForm();

    protected addWorkflow() {
        this.addWorkflowForm.submit(value => {
            return this.workflowsState.add(value);
        }, { resetAfterSubmit: true });
    }

    protected cancel() {
        this.addWorkflowForm.reset();
    }
}
