/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { RootViewComponent } from '../../modals/root-view.component';
import { AutocompleteComponent, AutocompleteSource } from './autocomplete.component';

type User = { email: string; id: string };

const USERS: User[] = [
    { email: 'mail1@squidex.io', id: '1' },
    { email: 'mail2@squidex.io', id: '2' },
];

const USERS_SOURCE: AutocompleteSource = {
    find(query: string) {
        return of(USERS.filter(x => x.email.indexOf(query) >= 0));
    },
};

@Component({
    imports: [AutocompleteComponent, RootViewComponent],
    template: `
        <sqx-root-view>
            <sqx-autocomplete
                debounceTime="0"
                displayProperty="email"
                [itemsSource]="source"
                [startCharacter]="startCharacter()"
                [(value)]="value"
                [valueProperty]="valueProperty()" />
        </sqx-root-view>
    `,
})
class TestHostComponent {
    public readonly source = USERS_SOURCE;

    public readonly startCharacter = signal('');

    public readonly value = signal<any>(null);

    public readonly valueProperty = signal('');
}

describe('AutocompleteComponent', () => {
    beforeEach(() => {
        TestBed.configureTestingModule({
            imports: [TestHostComponent],
        });
    });

    it('should set selected item as value', async () => {
        const { host, input } = render('', '');

        await typeAndSelect(input, 'mail2');

        expect(host.value()).toBe(USERS[1]);
        expect(input.value).toEqual('mail2@squidex.io');
    });

    it('should set value property of selected item as value', async () => {
        const { host, input } = render('', 'id');

        await typeAndSelect(input, 'mail2');

        expect(host.value()).toEqual('2');
        expect(input.value).toEqual('mail2@squidex.io');
    });

    it('should set complete text as value if start character is used', async () => {
        const { host, input } = render('@', '');

        await typeAndSelect(input, 'Hello @mail2');

        expect(host.value()).toEqual('Hello @mail2@squidex.io');
        expect(input.value).toEqual('Hello @mail2@squidex.io');
    });

    it('should ignore value property if start character is used', async () => {
        const { host, input } = render('@', 'id');

        await typeAndSelect(input, 'Hello @mail2');

        expect(host.value()).toEqual('Hello @mail2@squidex.io');
        expect(input.value).toEqual('Hello @mail2@squidex.io');
    });

    function render(startCharacter: string, valueProperty: string) {
        const fixture = TestBed.createComponent(TestHostComponent);

        fixture.componentInstance.startCharacter.set(startCharacter);
        fixture.componentInstance.valueProperty.set(valueProperty);
        fixture.detectChanges();

        const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;

        return { host: fixture.componentInstance, input, fixture };
    }

    async function typeAndSelect(input: HTMLInputElement, text: string) {
        input.value = text;
        input.setSelectionRange(text.length, text.length);
        input.dispatchEvent(new KeyboardEvent('keydown', { key: text[text.length - 1] }));
        input.dispatchEvent(new Event('input'));

        await new Promise(resolve => setTimeout(resolve, 10));

        input.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown' }));
        input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));

        TestBed.tick();
    }
});
