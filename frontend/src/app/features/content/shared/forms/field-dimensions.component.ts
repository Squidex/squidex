/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, computed, input, model } from '@angular/core';
import { AppPartitionDto, TooltipDirective, TranslatePipe } from '@app/shared';

export type PartitionSelection = Readonly<{ allLanguages: boolean; dimensions: Readonly<Record<string, string>> }>;

@Component({
    selector: 'sqx-field-dimensions',
    styleUrls: ['./field-dimensions.component.scss'],
    templateUrl: './field-dimensions.component.html',
    imports: [
        TooltipDirective,
        TranslatePipe,
    ],
})
export class FieldDimensionsComponent {
    /** The custom partition of the field. */
    public readonly partition = input.required<AppPartitionDto>();

    /** The selected dimension values. Dimensions without a value are wildcards. */
    public readonly selection = model.required<PartitionSelection>();

    protected readonly dimensions = computed(() => {
        return this.partition().dimensions.filter(x => !x.isLanguage);
    });

    protected readonly hasLanguage = computed(() => {
        return this.partition().dimensions.some(x => x.isLanguage);
    });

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

    protected toggleAllLanguages() {
        this.selection.update(x => ({ ...x, allLanguages: !x.allLanguages }));
    }
}
