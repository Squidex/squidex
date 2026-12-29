/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, computed, inject, input } from '@angular/core';
import { ApiUrlConfig, AppDto, ClientDto, CopyDirective, MarkdownDirective, TranslatePipe } from '@app/shared';

const SECRET_MASK = '••••••••';

@Component({
    selector: 'sqx-website-card',
    styleUrls: ['./website-card.component.scss'],
    templateUrl: './website-card.component.html',
    imports: [
        CopyDirective,
        MarkdownDirective,
        TranslatePipe,
    ],
})
export class WebsiteCardComponent {
    private readonly apiUrl = inject(ApiUrlConfig);

    /** The app of the dashboard. */
    public readonly app = input.required<AppDto>();

    /** The client for the website. Shows a hint when the app has no such client. */
    public readonly client = input<ClientDto>();

    protected readonly env = computed(() => {
        return this.buildEnv(this.client()?.secret);
    });

    protected readonly envMasked = computed(() => {
        // The dashboard is often visible to others, for example when the screen is shared.
        return this.buildEnv(SECRET_MASK);
    });

    private buildEnv(secret?: string) {
        const appName = this.app().name;

        return [
            `SQUIDEX_URL=${this.apiUrl.value.replace(/\/$/, '')}`,
            `SQUIDEX_APP_NAME=${appName}`,
            `SQUIDEX_CLIENT_ID=${appName}:${this.client()?.id}`,
            `SQUIDEX_CLIENT_SECRET=${secret}`,
        ].join('\n');
    }
}
