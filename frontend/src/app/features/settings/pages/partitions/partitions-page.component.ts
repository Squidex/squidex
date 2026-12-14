/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { LayoutComponent, ListViewComponent, PartitionsState, ShortcutDirective, SidebarMenuDirective, TitleComponent, TooltipDirective, TranslatePipe } from '@app/shared';
import { PartitionAddFormComponent } from './partition-add-form.component';
import { PartitionComponent } from './partition.component';

@Component({
    selector: 'sqx-partitions-page',
    styleUrls: ['./partitions-page.component.scss'],
    templateUrl: './partitions-page.component.html',
    imports: [
        LayoutComponent,
        ListViewComponent,
        PartitionAddFormComponent,
        PartitionComponent,
        RouterLink,
        RouterLinkActive,
        RouterOutlet,
        ShortcutDirective,
        SidebarMenuDirective,
        TitleComponent,
        TooltipDirective,
        TranslatePipe,
    ],
})
export class PartitionsPageComponent {
    protected readonly partitionsState = inject(PartitionsState);

    constructor() {
        this.partitionsState.load(true);
    }

    protected reload() {
        this.partitionsState.load(true);
    }
}
