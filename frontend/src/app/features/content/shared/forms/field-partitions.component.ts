/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { booleanAttribute, Component, computed, inject, input, numberAttribute, signal, untracked } from '@angular/core';
import { AppLanguageDto, AppPartitionDto, CommentsState, EditContentForm, FieldForm, FieldItemForm, formatPartitionKey, isCustomPartitionKey, LocalizerService, parsePartitionKey, PARTITION_WILDCARD, TranslatePipe } from '@app/shared';
import { FieldDimensionsComponent, PartitionSelection } from './field-dimensions.component';
import { FieldEditorComponent } from './field-editor.component';

type FieldPartition = { key: string; label: string; form: FieldItemForm };

@Component({
    selector: 'sqx-field-partitions',
    styleUrls: ['./field-partitions.component.scss'],
    templateUrl: './field-partitions.component.html',
    imports: [
        FieldDimensionsComponent,
        FieldEditorComponent,
        TranslatePipe,
    ],
})
export class FieldPartitionsComponent {
    private readonly localizer = inject(LocalizerService);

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

    /** The selected language. */
    public readonly language = input.required<AppLanguageDto>();

    /** All languages of the app. */
    public readonly languages = input.required<ReadonlyArray<AppLanguageDto>>();

    /** The custom partition of the field. */
    public readonly partition = input.required<AppPartitionDto>();

    /** Shows the partitions of all languages, otherwise only the ones for the selected language. */
    public readonly showAllLanguages = input(false, { transform: booleanAttribute });

    protected readonly selection = signal<PartitionSelection>({ allLanguages: false, dimensions: {} });

    protected readonly partitions = computed(() => {
        const formModel = this.formModel();
        const languageCode = this.language().iso2Code;
        const showAllLanguages = this.showAllLanguages();

        const result: FieldPartition[] = [];

        for (const key of formModel.customPartitionKeys()) {
            const { language, dimensions } = parsePartitionKey(key);
            if (!showAllLanguages && language && language !== languageCode) {
                continue;
            }

            // Building the form does not change the model, but creates signals.
            const form = untracked(() => formModel.getPartition(key));

            result.push({ key, label: this.describe(language, dimensions), form });
        }

        return result;
    });

    protected readonly hasLanguage = computed(() => {
        return this.partition().dimensions.some(x => x.isLanguage);
    });

    protected readonly newKey = computed(() => {
        const selection = this.selection();

        return formatPartitionKey(selection.allLanguages || !this.hasLanguage() ? null : this.language().iso2Code, selection.dimensions);
    });

    protected readonly canAdd = computed(() => {
        const key = this.newKey();

        // Without a language, the wildcard is the base value of the main editor.
        if (!this.hasLanguage() && key === PARTITION_WILDCARD) {
            return false;
        }

        return isCustomPartitionKey(key) && !this.formModel().customPartitionKeys().includes(key);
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

    private describe(language: string | null, dimensions: Record<string, string>) {
        const parts: string[] = [];

        if (language) {
            parts.push(this.languages().find(x => x.iso2Code === language)?.englishName || language);
        } else if (this.hasLanguage()) {
            parts.push(this.localizer.getOrKey('contents.partitionAllLanguages'));
        }

        for (const dimension of this.partition().dimensions) {
            const valueKey = dimensions[dimension.key];
            if (dimension.isLanguage || !valueKey) {
                continue;
            }

            const value = dimension.values?.find(x => x.key === valueKey);

            parts.push(`${dimension.name || dimension.key}: ${value?.name || valueKey}`);
        }

        return `(${parts.join(', ')})`;
    }
}
