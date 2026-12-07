/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ApiUrlConfig, ThemeService } from '@app/framework';
import { AuthService } from '@app/shared/internal';
import { TestValues } from '../../state/_test-helpers';
import { IFrameCardComponent } from './iframe-card.component';

describe('IFrameCardComponent', () => {
    it('should load safe url in iframe', () => {
        const iframe = createIFrame('https://squidex.io/card');

        expect(iframe.src).toEqual('https://squidex.io/card');
    });

    ['javascript:alert(1)', ' JavaScript:alert(1)', 'data:text/html,<script>alert(1)</script>', undefined].forEach(url => {
        it(`should not load unsafe url ${url} in iframe`, () => {
            const iframe = createIFrame(url);

            expect(iframe.src).toEqual('about:blank');
        });
    });
});

function createIFrame(src: string | undefined) {
    TestBed.configureTestingModule({
        providers: [
            { provide: ApiUrlConfig, useValue: new ApiUrlConfig('http://service/p/') },
            { provide: AuthService, useValue: TestValues.authService.object },
            { provide: ThemeService, useValue: { theme: signal('light') } },
        ],
    });

    const fixture = TestBed.createComponent(IFrameCardComponent);

    fixture.componentRef.setInput('options', { name: 'Card', src });
    fixture.detectChanges();

    return fixture.nativeElement.querySelector('iframe') as HTMLIFrameElement;
}
