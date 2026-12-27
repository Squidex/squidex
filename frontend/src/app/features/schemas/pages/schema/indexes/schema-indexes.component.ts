/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */


import { Component, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { timer } from 'rxjs';
import { CodeComponent, dialog, IndexesState, LanguagesState, ListViewComponent, MarkdownDirective, ModalDirective, SchemaDto, switchSafe, TranslatePipe, UIOptions } from '@app/shared';
import { IndexFormComponent } from './index-form.component';
import { IndexComponent } from './index.component';

@Component({
    selector: 'sqx-schema-indexes',
    styleUrls: ['./schema-indexes.component.scss'],
    templateUrl: './schema-indexes.component.html',
    imports: [
        CodeComponent,
        IndexComponent,
        IndexFormComponent,
        ListViewComponent,
        MarkdownDirective,
        ModalDirective,
        TranslatePipe,
    ],
})
export class SchemaIndexesComponent {
    private readonly uiOptions = inject(UIOptions);
    protected readonly indexesState = inject(IndexesState);
    protected readonly languagesState = inject(LanguagesState);
    protected readonly canCreateIndexes = this.uiOptions.value.canCreateIndexes;

    /** The schema to manage the indexes for. */
    public readonly schema = input.required<SchemaDto>();

    protected readonly addIndexDialog = dialog();

    constructor() {
        this.indexesState.load();

        timer(3000, 3000).pipe(
            switchSafe(() => this.indexesState.load(false, true)),
            takeUntilDestroyed())
            .subscribe();

        this.languagesState.load();
    }
}
