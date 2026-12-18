/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiUrlConfig, HTTP, mapVersioned, pretifyError, Resource, Versioned, VersionOrTag } from '@app/framework';
import { AddAppPartitionDto, AppPartitionsDto, UpdateAppPartitionDto } from '../model';

@Service()
export class PartitionsService {
    private readonly apiUrl = inject(ApiUrlConfig);
    private readonly http = inject(HttpClient);

    public getPartitions(appName: string): Observable<Versioned<AppPartitionsDto>> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/partitions`);

        return HTTP.getVersioned(this.http, url).pipe(
            mapVersioned(({ body }) => {
                return AppPartitionsDto.fromJSON(body);
            }),
            pretifyError('i18n:appPartitions.loadFailed'));
    }

    public postPartition(appName: string, dto: AddAppPartitionDto, version: VersionOrTag): Observable<Versioned<AppPartitionsDto>> {
        const url = this.apiUrl.buildUrl(`api/apps/${appName}/partitions`);

        return HTTP.postVersioned(this.http, url, dto.toJSON(), version).pipe(
            mapVersioned(({ body }) => {
                return AppPartitionsDto.fromJSON(body);
            }),
            pretifyError('i18n:appPartitions.addFailed'));
    }

    public putPartition(appName: string, resource: Resource, dto: UpdateAppPartitionDto, version: VersionOrTag): Observable<Versioned<AppPartitionsDto>> {
        const link = resource._links['update'];

        const url = this.apiUrl.buildUrl(link.href);

        return HTTP.requestVersioned(this.http, link.method, url, version, dto.toJSON()).pipe(
            mapVersioned(({ body }) => {
                return AppPartitionsDto.fromJSON(body);
            }),
            pretifyError('i18n:appPartitions.updateFailed'));
    }

    public deletePartition(appName: string, resource: Resource, version: VersionOrTag): Observable<Versioned<AppPartitionsDto>> {
        const link = resource._links['delete'];

        const url = this.apiUrl.buildUrl(link.href);

        return HTTP.requestVersioned(this.http, link.method, url, version).pipe(
            mapVersioned(({ body }) => {
                return AppPartitionsDto.fromJSON(body);
            }),
            pretifyError('i18n:appPartitions.deleteFailed'));
    }
}
