/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, computed, input, model } from '@angular/core';
import { AppLanguageDto, AppPartitionDto } from '@app/shared';

export type PartitionSelection = Readonly<Record<string, string>>;

type DimensionOption = Readonly<{ key: string; name: string; values: ReadonlyArray<{ key: string; name: string }> }>;

@Component({
    selector: 'sqx-field-dimensions',
    styleUrls: ['./field-dimensions.component.scss'],
    templateUrl: './field-dimensions.component.html',
})
export class FieldDimensionsComponent {
    /** All languages of the app. */
    public readonly languages = input.required<ReadonlyArray<AppLanguageDto>>();

    /** The custom partition of the field. */
    public readonly partition = input.required<AppPartitionDto>();

    /** The selected dimension values. Dimensions without a value are wildcards. */
    public readonly selection = model.required<PartitionSelection>();

    protected readonly dimensions = computed<ReadonlyArray<DimensionOption>>(() => {
        const languages = this.languages();

        return this.partition().dimensions.map(dimension => {
            const { key, name, isLanguage, values } = dimension;

            return {
                key: key,
                name: name || key,
                values: isLanguage ?
                    mapLanguages() :
                    mapValues(),
            };

            function mapValues(): { key: string; name: string; }[] {
                return values?.map(x => ({ key: x.key, name: x.name || x.key })) || [];
            }

            function mapLanguages(): { key: string; name: string; }[] {
                return languages.map(x => ({ key: x.iso2Code, name: x.iso2Code }));
            }
        });
    });

    protected change(dimension: DimensionOption, value: string) {
        this.selection.update(x => {
            const result = { ...x };

            if (value) {
                result[dimension.key] = value;
            } else {
                delete result[dimension.key];
            }

            return result;
        });
    }
}
