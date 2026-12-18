/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { NgTemplateOutlet } from '@angular/common';
import { booleanAttribute, Component, computed, input, numberAttribute, signal, TemplateRef } from '@angular/core';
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
    /** The buttons of the field, which are shown next to the field name. */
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

    /** Indicates if the field is shown next to another version. */
    public readonly isComparing = input.required<boolean, unknown>({ transform: booleanAttribute });

    /** Indicates if values cannot be added or removed. */
    public readonly isReadonly = input<boolean, unknown>(false, { transform: booleanAttribute });

    /** The selected language, which is used for values without a language. */
    public readonly language = input.required<AppLanguageDto>();

    /** All languages of the app. */
    public readonly languages = input.required<ReadonlyArray<AppLanguageDto>>();

    /** The custom partition of the field. */
    public readonly partition = input.required<AppPartitionDto>();

    protected readonly selection = signal<PartitionSelection>({});

    protected readonly partitions = computed(() => {
        const formModel = this.formModel();
        const languages = this.languages();
        const languageKey = this.partition().dimensions.find(x => x.isLanguage)?.key;

        const result: FieldPartition[] = [];

        for (const key of formModel.customPartitionKeys()) {
            const dimensions = parsePartitionKey(key);
            const dimensionsLanguage = languageKey ? dimensions[languageKey] : null;

            result.push({ key, label: this.describe(dimensions), form: formModel.getPartition(key), language: languages.find(x => x.iso2Code === dimensionsLanguage) || this.language() });
        }

        return result;
    });

    protected readonly newKey = computed(() => {
        return formatPartitionKey(this.selection());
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
    }

    private describe(dimensions: Record<string, string>) {
        const parts: string[] = [];

        for (const dimension of this.partition().dimensions) {
            const valueKey = dimensions[dimension.key];
            const value = valueKey ? dimension.values?.find(x => x.key === valueKey)?.name || valueKey : '*';

            parts.push(`${dimension.name || dimension.key}: ${value}`);
        }

        return parts.join(', ');
    }
}
