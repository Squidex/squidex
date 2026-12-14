/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, numberAttribute, signal, TemplateRef, untracked } from '@angular/core';
import { AppLanguageDto, AppPartitionDto, CommentsState, EditContentForm, FieldForm, FieldItemForm, formatPartitionKey, MenuComponent, MenuItemComponent, parsePartitionKey, TranslatePipe } from '@app/shared';
import { FieldDimensionsComponent, PartitionSelection } from './field-dimensions.component';
import { FieldEditorComponent } from './field-editor.component';

type FieldPartition = { key: string; label: string; form: FieldItemForm; language: AppLanguageDto };

@Component({
    selector: 'sqx-field-partitions',
    styleUrls: ['./field-partitions.component.scss'],
    templateUrl: './field-partitions.component.html',
    imports: [
        FieldDimensionsComponent,
        FieldEditorComponent,
        MenuComponent,
        MenuItemComponent,
        NgTemplateOutlet,
        TranslatePipe,
    ],
})
export class FieldPartitionsComponent {
    /** The buttons of the field, which are shown for the first value. */
    public readonly buttons = input<TemplateRef<unknown>>();

    /** The comments of the content, if comments are enabled. */
    public readonly comments = input<CommentsState | null>();

    /** The content form the field belongs to. */
    public readonly form = input.required<EditContentForm>();

    /** Additional context information that is passed to custom editors. */
    public readonly formContext = input.required<any>();

    /** The nesting level of the field, 0 for root fields. */
    public readonly formLevel = input.required<number, unknown>({ transform: numberAttribute });

    /** The form model of the custom partitioned field. */
    public readonly formModel = input.required<FieldForm>();

    /** Indicates if the chat bot can be used. */
    public readonly hasChatBot = input.required<boolean>();

    /** Indicates if the field is collapsed. */
    public readonly isCollapsed = input.required<boolean>();

    /** The selected language, which is used for values without a language. */
    public readonly language = input.required<AppLanguageDto>();

    /** All languages of the app. */
    public readonly languages = input.required<ReadonlyArray<AppLanguageDto>>();

    /** The custom partition of the field. */
    public readonly partition = input.required<AppPartitionDto>();

    protected readonly collapsedKeys = signal<ReadonlySet<string>>(new Set());

    protected readonly selection = signal<PartitionSelection>({ language: '', dimensions: {} });

    protected readonly partitions = computed(() => {
        const formModel = this.formModel();
        const languages = this.languages();

        const result: FieldPartition[] = [];

        for (const key of formModel.customPartitionKeys()) {
            const { language, dimensions } = parsePartitionKey(key);

            // Building the form does not change the model, but creates signals.
            const form = untracked(() => formModel.getPartition(key));

            result.push({ key, label: this.describe(language, dimensions), form, language: languages.find(x => x.iso2Code === language) || this.language() });
        }

        return result;
    });

    protected readonly hasLanguage = computed(() => {
        return this.partition().dimensions.some(x => x.isLanguage);
    });

    protected readonly newKey = computed(() => {
        const selection = this.selection();

        return formatPartitionKey(this.hasLanguage() && selection.language ? selection.language : null, selection.dimensions);
    });

    protected readonly canAdd = computed(() => {
        return !this.formModel().customPartitionKeys().includes(this.newKey());
    });

    protected add() {
        if (!this.canAdd()) {
            return;
        }

        this.formModel().addPartition(this.newKey());
    }

    protected remove(key: string) {
        this.formModel().removePartition(key);
        this.collapsedKeys.update(x => new Set([...x].filter(y => y !== key)));
    }

    protected toggle(key: string) {
        this.collapsedKeys.update(x => {
            const update = new Set(x);

            if (update.has(key)) {
                update.delete(key);
            } else {
                update.add(key);
            }

            return update;
        });
    }

    private describe(language: string | null, dimensions: Record<string, string>) {
        const parts: string[] = [];

        for (const dimension of this.partition().dimensions) {
            const name = dimension.name || dimension.key;

            if (dimension.isLanguage) {
                parts.push(`${name}: ${language || '*'}`);
            } else {
                const valueKey = dimensions[dimension.key];
                const value = valueKey ? dimension.values?.find(x => x.key === valueKey)?.name || valueKey : '*';

                parts.push(`${name}: ${value}`);
            }
        }

        return parts.join(', ');
    }
}
