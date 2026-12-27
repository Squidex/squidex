/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, RouteReuseStrategy, RouterOutlet } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AppRouteReuseStrategy } from './app-route-reuse-strategy';

@Component({ template: '<router-outlet />', imports: [RouterOutlet] })
class PageComponent {}

@Component({ template: 'History' })
class HistoryComponent {}

@Component({ template: 'Sidebar' })
class SidebarComponent {}

describe('AppRouteReuseStrategy', () => {
    beforeEach(() => {
        const data = { reuseId: 'page' };

        TestBed.configureTestingModule({
            providers: [
                provideRouter([
                    { path: 'new', component: PageComponent, data },
                    { path: 'other', component: PageComponent },
                    {
                        path: ':id',
                        component: PageComponent,
                        data,
                        children: [
                            { path: 'history', component: HistoryComponent },
                            { path: 'sidebar', component: SidebarComponent },
                        ],
                    },
                ]),
                { provide: RouteReuseStrategy, useClass: AppRouteReuseStrategy },
            ],
        });
    });

    it('should switch between child routes when parent has reuse id', async () => {
        const harness = await RouterTestingHarness.create();

        const page = await harness.navigateByUrl('/1/history');
        expect(harness.routeNativeElement?.parentElement?.textContent).toContain('History');

        const pageAfter = await harness.navigateByUrl('/1/sidebar');
        expect(harness.routeNativeElement?.parentElement?.textContent).toContain('Sidebar');
        expect(harness.routeNativeElement?.parentElement?.textContent).not.toContain('History');
        expect(pageAfter).toBe(page);
    });

    it('should reuse component when routes have same reuse id', async () => {
        const harness = await RouterTestingHarness.create();

        const page = await harness.navigateByUrl('/new');
        const pageAfter = await harness.navigateByUrl('/1');

        expect(pageAfter).toBe(page);
    });

    it('should not reuse component when route has no reuse id', async () => {
        const harness = await RouterTestingHarness.create();

        const page = await harness.navigateByUrl('/new');
        const pageAfter = await harness.navigateByUrl('/other');

        expect(pageAfter).not.toBe(page);
    });
});
