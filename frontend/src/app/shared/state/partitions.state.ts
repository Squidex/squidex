/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { inject, Service } from '@angular/core';
import { Observable, of } from 'rxjs';
import { finalize, tap } from 'rxjs/operators';
import { debug, DialogService, LoadingState, shareSubscribed, State, VersionTag } from '@app/framework';
import { AddAppPartitionDto, AppPartitionDto, AppPartitionsDto, UpdateAppPartitionDto } from '../model';
import { PartitionsService } from '../services/partitions.service';
import { AppsState } from './apps.state';

interface Snapshot extends LoadingState {
    // The current partitions.
    partitions: ReadonlyArray<AppPartitionDto>;

    // The app version.
    version: VersionTag;

    // Indicates if the user can create new partitions.
    canCreate?: boolean;
}

@Service()
export class PartitionsState extends State<Snapshot> {
    private readonly appsState = inject(AppsState);
    private readonly dialogs = inject(DialogService);
    private readonly partitionsService = inject(PartitionsService);

    public readonly partitions =
        this.project(x => x.partitions);

    public readonly isLoaded =
        this.project(x => x.isLoaded === true);

    public readonly isLoading =
        this.project(x => x.isLoading === true);

    public readonly canCreate =
        this.project(x => x.canCreate === true);

    public get appName() {
        return this.appsState.appName;
    }

    constructor() {
        super({ partitions: [], version: VersionTag.EMPTY });

        debug(this, 'partitions');
    }

    public load(isReload = false): Observable<any> {
        if (!isReload) {
            this.resetState('Loading Initial');
        }

        // The partitions are also loaded for contents and schemas, where users without permissions just do not see them.
        if (!this.appsState.selectedApp()?.canReadPartitions) {
            this.next({ isLoaded: true }, 'Loading Skipped');
            return of(null);
        }

        return this.loadInternal(isReload);
    }

    private loadInternal(isReload: boolean): Observable<any> {
        this.next({ isLoading: true });

        return this.partitionsService.getPartitions(this.appName).pipe(
            tap(({ version, payload }) => {
                if (isReload) {
                    this.dialogs.notifyInfo('i18n:appPartitions.reloaded');
                }

                this.replacePartitions(payload, version);
            }),
            finalize(() => {
                this.next({ isLoading: false }, 'Loading Done');
            }),
            shareSubscribed(this.dialogs));
    }

    public add(request: AddAppPartitionDto): Observable<any> {
        return this.partitionsService.postPartition(this.appName, request, this.version).pipe(
            tap(({ version, payload }) => {
                this.replacePartitions(payload, version);
            }),
            shareSubscribed(this.dialogs));
    }

    public update(partition: AppPartitionDto, request: UpdateAppPartitionDto): Observable<any> {
        return this.partitionsService.putPartition(this.appName, partition, request, this.version).pipe(
            tap(({ version, payload }) => {
                this.dialogs.notifyInfo('i18n:appPartitions.saved');

                this.replacePartitions(payload, version);
            }),
            shareSubscribed(this.dialogs));
    }

    public delete(partition: AppPartitionDto): Observable<any> {
        return this.partitionsService.deletePartition(this.appName, partition, this.version).pipe(
            tap(({ version, payload }) => {
                this.replacePartitions(payload, version);
            }),
            shareSubscribed(this.dialogs));
    }

    public get(key: string | undefined): AppPartitionDto | undefined {
        return this.partitions().find(x => x.key === key);
    }

    private replacePartitions(payload: AppPartitionsDto, version: VersionTag) {
        const { canCreate, items: partitions } = payload;

        this.next({
            canCreate,
            isLoaded: true,
            isLoading: false,
            partitions,
            version,
        }, 'Loading Success / Updated');
    }

    private get version() {
        return this.snapshot.version;
    }
}

export const PARTITION_WILDCARD = '*';

export function formatPartitionKey(language: string | null, dimensions: Record<string, string | null | undefined>) {
    const parts: string[] = [];

    if (language) {
        parts.push(language);
    }

    // The other dimensions are sorted by key and wildcards are omitted, like in the backend.
    const keys = Object.keys(dimensions).filter(x => !!dimensions[x]).sort(compareOrdinalIgnoreCase);

    for (const key of keys) {
        parts.push(`${key}=${dimensions[key]}`);
    }

    return parts.length > 0 ? parts.join(';') : PARTITION_WILDCARD;
}

export function parsePartitionKey(key: string) {
    const dimensions: Record<string, string> = {};

    let language: string | null = null;

    if (key === PARTITION_WILDCARD) {
        return { language, dimensions };
    }

    for (const part of key.split(';')) {
        const separator = part.indexOf('=');

        if (separator < 0) {
            language = part;
        } else {
            dimensions[part.substring(0, separator)] = part.substring(separator + 1);
        }
    }

    return { language, dimensions };
}

function compareOrdinalIgnoreCase(lhs: string, rhs: string) {
    const lhsUpper = lhs.toUpperCase();
    const rhsUpper = rhs.toUpperCase();

    return lhsUpper < rhsUpper ? -1 : (lhsUpper > rhsUpper ? 1 : 0);
}
