/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { AppsPageComponent } from './pages/apps-page.component';

export const APPS_ROUTES: Routes = [
    {
        path: '',
        component: AppsPageComponent,
    },
    {
        path: 'create',
        component: AppsPageComponent,
        // Without a template it could also be an app with this name.
        canMatch: [() => !!inject(Router).getCurrentNavigation()?.extractedUrl.queryParams.template],
    },
];
