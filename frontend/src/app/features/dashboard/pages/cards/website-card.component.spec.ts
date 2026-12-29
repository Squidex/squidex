/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { TestBed } from '@angular/core/testing';
import { ApiUrlConfig, AppDto, ClientDto } from '@app/shared';
import { WebsiteCardComponent } from './website-card.component';

describe('WebsiteCardComponent', () => {
    it('should only provide secret for copying', () => {
        TestBed.configureTestingModule({
            providers: [
                { provide: ApiUrlConfig, useValue: new ApiUrlConfig('https://squidex.io/') },
            ],
        });

        TestBed.overrideComponent(WebsiteCardComponent, { set: { template: '', imports: [] } });

        const fixture = TestBed.createComponent(WebsiteCardComponent);

        fixture.componentRef.setInput('app', new AppDto({ name: 'my-app', _links: {} } as any));
        fixture.componentRef.setInput('client', new ClientDto({ id: 'starter-client', secret: 'my-secret', _links: {} } as any));

        const card = fixture.componentInstance;

        expect(card['env']()).toEqual([
            'SQUIDEX_URL=https://squidex.io',
            'SQUIDEX_APP_NAME=my-app',
            'SQUIDEX_CLIENT_ID=my-app:starter-client',
            'SQUIDEX_CLIENT_SECRET=my-secret',
        ].join('\n'));
        expect(card['envMasked']()).not.toContain('my-secret');
    });
});
