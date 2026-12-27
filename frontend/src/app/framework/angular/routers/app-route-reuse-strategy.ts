/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { ActivatedRouteSnapshot, BaseRouteReuseStrategy } from '@angular/router';

export class AppRouteReuseStrategy extends BaseRouteReuseStrategy {
    public shouldReuseRoute(future: ActivatedRouteSnapshot, curr: ActivatedRouteSnapshot) {
        if (future.routeConfig === curr.routeConfig) {
            return true;
        }

        // Do not use the data of the snapshot, because it also contains the data of the parent routes.
        const reuseId = future.routeConfig?.data?.['reuseId'];

        return !!reuseId && reuseId === curr.routeConfig?.data?.['reuseId'];
    }
}
