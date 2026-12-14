/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, input, model } from '@angular/core';
import { AppLanguageDto, AppPartitionDto } from '@app/shared';

export type PartitionSelection = Readonly<{ language: string; dimensions: Readonly<Record<string, string>> }>;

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

    protected changeLanguage(language: string) {
        this.selection.update(x => ({ ...x, language }));
    }

    protected changeDimension(key: string, value: string) {
        this.selection.update(x => {
            const dimensions = { ...x.dimensions };

            if (value) {
                dimensions[key] = value;
            } else {
                delete dimensions[key];
            }

            return { ...x, dimensions };
        });
    }
}
