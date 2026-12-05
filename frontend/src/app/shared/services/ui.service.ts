/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiUrlConfig } from '@app/framework';

export type UISettingsDto = Readonly<{
    // True, if the user has the permissions to create a new app.
    canCreateApps?: boolean;
}> & Record<string, any>;

@Service()
export class UIService {
    private readonly apiUrl = inject(ApiUrlConfig);
    private readonly http = inject(HttpClient);

    public getCommonSettings(): Observable<UISettingsDto> {
        const url = this.apiUrl.buildUrl('api/ui/settings');

        return this.http.get<UISettingsDto>(url).pipe(
            catchError(() => {
                return of({ mapType: 'OSM', mapKey: '', canCreateApps: true });
            }));
    }

    public getAppSharedSettings(appName: string): Observable<{}> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/ui/settings`);

        return this.http.get<{}>(url).pipe(
            catchError(() => {
                return of({});
            }));
    }

    public getAppUserSettings(appName: string): Observable<{}> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/ui/settings/me`);

        return this.http.get<{}>(url).pipe(
            catchError(() => {
                return of({});
            }));
    }

    public putCommonSetting(key: string, value: any): Observable<any> {
        const url = this.apiUrl.buildUrl(`api/ui/settings/${encodeURIComponent(key)}`);

        return this.http.put(url, { value });
    }

    public putAppSharedSetting(appName: string, key: string, value: any): Observable<any> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/ui/settings/${encodeURIComponent(key)}`);

        return this.http.put(url, { value });
    }

    public putAppUserSetting(appName: string, key: string, value: any): Observable<any> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/ui/settings/me/${encodeURIComponent(key)}`);

        return this.http.put(url, { value });
    }

    public deleteCommonSetting(key: string): Observable<any> {
        const url = this.apiUrl.buildUrl(`api/ui/settings/${encodeURIComponent(key)}`);

        return this.http.delete(url);
    }

    public deleteAppSharedSetting(appName: string, key: string): Observable<any> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/ui/settings/${encodeURIComponent(key)}`);

        return this.http.delete(url);
    }

    public deleteAppUserSetting(appName: string, key: string): Observable<any> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/ui/settings/me/${encodeURIComponent(key)}`);

        return this.http.delete(url);
    }
}
