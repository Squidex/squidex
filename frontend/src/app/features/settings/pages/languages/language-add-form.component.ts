/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, computed, inject, input } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FormField } from '@angular/forms/signals';
import { Observable, of } from 'rxjs';
import { addLanguageForm, AutocompleteComponent, AutocompleteSource, ControlErrorsComponent, FormHintComponent, LanguageDto, LanguagesState, StringHelper, TranslatePipe } from '@app/shared';

class LanguageSource implements AutocompleteSource {
    constructor(
        protected readonly languages: ReadonlyArray<LanguageDto>,
    ) {
    }

    public find(query: string): Observable<ReadonlyArray<any>> {
        if (!query) {
            return of(this.languages);
        }

        const regex = StringHelper.searchRegex(query);

        const results: LanguageDto[] = [];
        const result = this.languages.find(x => x.iso2Code === query);

        if (result) {
            results.push(result);
        }

        results.push(...this.languages.filter(x =>
            x.iso2Code !== query && (
            regex.test(x.iso2Code) ||
            regex.test(x.englishName))));

        return of(results);
    }
}

@Component({
    selector: 'sqx-language-add-form',
    styleUrls: ['./language-add-form.component.scss'],
    templateUrl: './language-add-form.component.html',
    imports: [
        AutocompleteComponent,
        ControlErrorsComponent,
        FormField,
        FormHintComponent,
        FormsModule,
        TranslatePipe,
    ],
})
export class LanguageAddFormComponent {
    private readonly languagesState = inject(LanguagesState);

    /** The languages that can still be added to the app. */
    public readonly newLanguages = input<ReadonlyArray<LanguageDto>>([]);

    protected readonly addLanguageForm = addLanguageForm();

    protected readonly addLanguagesSource = computed(() => {
        return new LanguageSource(this.newLanguages());
    });

    protected addLanguage() {
        this.addLanguageForm.submit(value => {
            return this.languagesState.add(value.language);
        }, { resetAfterSubmit: true });
    }

    protected cancel() {
        this.addLanguageForm.reset();
    }
}
