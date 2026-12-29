/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, computed, inject, input, linkedSignal, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@angular/forms/signals';
import { tap } from 'rxjs/operators';
import { FocusOnInitDirective, FormAlertComponent, FormErrorComponent, FormHintComponent, FormRowComponent, MarkdownDirective, ModalDialogComponent, TextInputDirective, TooltipDirective, TranslatePipe } from '@app/framework';
import { AppDto, AppsState, CreateAppDto, createAppForm, TemplateDto } from '@app/shared/internal';

@Component({
    selector: 'sqx-app-form',
    styleUrls: ['./app-form.component.scss'],
    templateUrl: './app-form.component.html',
    imports: [
        FocusOnInitDirective,
        FormAlertComponent,
        FormErrorComponent,
        FormField,
        FormHintComponent,
        FormRowComponent,
        FormsModule,
        MarkdownDirective,
        ModalDialogComponent,
        TextInputDirective,
        TooltipDirective,
        TranslatePipe,
    ],
})
export class AppFormComponent {
    private readonly appsStore = inject(AppsState);

    /** Emits the created app, before the dialog is closed. */
    public readonly appCreate = output<AppDto>();

    /** Emits when the dialog is closed or the app has been created. */
    public readonly dialogClose = output();

    /** The template that is selected initially. Creates a blank app when not set. */
    public readonly template = input<TemplateDto>();

    /** The link to a template in GitHub. Cannot be changed by the user. */
    public readonly templateLink = input<string>();

    /** The templates to choose from. */
    public readonly templates = input.required<TemplateDto[]>();

    protected readonly createForm = createAppForm();

    protected readonly templateSelected = linkedSignal(() => this.template());

    protected readonly templateRepository = computed(() => {
        return this.templateLink()?.split('?')[0];
    });

    protected emitClose() {
        this.dialogClose.emit();
    }

    protected selectTemplate(template?: TemplateDto) {
        this.templateSelected.set(template);
    }

    protected async createApp() {
        const isCreated = await this.createForm.submit(value => {
            const request = new CreateAppDto({ ...value, template: this.templateLink() ?? this.templateSelected()?.name });

            return this.appsStore.create(request).pipe(
                tap(app => {
                    this.appCreate.emit(app);
                }));
        });

        if (isCreated) {
            this.emitClose();
        }
    }
}
