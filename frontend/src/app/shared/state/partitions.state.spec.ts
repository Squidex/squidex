/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { signal } from '@angular/core';
import { of, onErrorResumeNextWith, throwError } from 'rxjs';
import { IMock, It, Mock, Times } from 'typemoq';
import { createService } from '@app/framework/testing';
import { AddAppPartitionDto, AppsState, DialogService, PartitionsService, PartitionsState, versioned } from '@app/shared/internal';
import { createPartitions } from '../services/partitions.service.testing';
import { TestValues } from './_test-helpers';

describe('PartitionsState', () => {
    const { app, newVersion, version } = TestValues;

    const oldPartitions = createPartitions('1', '2');

    let appsState: IMock<AppsState>;
    let canReadPartitions: boolean;
    let dialogs: IMock<DialogService>;
    let partitionsService: IMock<PartitionsService>;
    let partitionsState: PartitionsState;

    beforeEach(() => {
        canReadPartitions = true;

        appsState = Mock.ofType<AppsState>();
        appsState.setup(x => x.appName)
            .returns(() => app);
        appsState.setup(x => x.selectedApp)
            .returns(() => signal(<any>{ name: app, canReadPartitions }));

        dialogs = Mock.ofType<DialogService>();

        partitionsService = Mock.ofType<PartitionsService>();
        partitionsState = createService(PartitionsState, [
            { provide: AppsState, useValue: appsState.object },
            { provide: DialogService, useValue: dialogs.object },
            { provide: PartitionsService, useValue: partitionsService.object },
        ]);
    });

    afterEach(() => {
        partitionsService.verifyAll();
    });

    describe('Loading', () => {
        it('should load partitions', () => {
            partitionsService.setup(x => x.getPartitions(app))
                .returns(() => of(versioned(version, oldPartitions))).verifiable();

            partitionsState.load().subscribe();

            expect(partitionsState.snapshot.isLoaded).toBeTruthy();
            expect(partitionsState.snapshot.isLoading).toBeFalsy();
            expect(partitionsState.snapshot.version).toEqual(version);
            expect(partitionsState.snapshot.partitions).toEqual(oldPartitions.items);
            expect(partitionsState.snapshot.canCreate).toBeTruthy();
            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.never());
        });

        it('should not load partitions if user has no permission', () => {
            canReadPartitions = false;

            partitionsState.load().subscribe();

            expect(partitionsState.snapshot.isLoaded).toBeTruthy();
            expect(partitionsState.snapshot.partitions).toEqual([]);
            partitionsService.verify(x => x.getPartitions(It.isAny()), Times.never());
        });

        it('should reset loading state if loading failed', () => {
            partitionsService.setup(x => x.getPartitions(app))
                .returns(() => throwError(() => 'Service Error'));

            partitionsState.load().pipe(onErrorResumeNextWith()).subscribe();

            expect(partitionsState.snapshot.isLoading).toBeFalsy();
        });

        it('should show notification on load if reload is true', () => {
            partitionsService.setup(x => x.getPartitions(app))
                .returns(() => of(versioned(version, oldPartitions))).verifiable();

            partitionsState.load(true).subscribe();

            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.once());
        });

        it('should get partition by key', () => {
            partitionsService.setup(x => x.getPartitions(app))
                .returns(() => of(versioned(version, oldPartitions))).verifiable();

            partitionsState.load().subscribe();

            expect(partitionsState.get('key_2')).toBe(oldPartitions.items[1]);
            expect(partitionsState.get('unknown')).toBeUndefined();
        });
    });

    describe('Updates', () => {
        beforeEach(() => {
            partitionsService.setup(x => x.getPartitions(app))
                .returns(() => of(versioned(version, oldPartitions))).verifiable();

            partitionsState.load().subscribe();
        });

        it('should update partitions if partition added', () => {
            const updated = createPartitions('1', '2', '3');

            const request = new AddAppPartitionDto({ key: 'regional' });

            partitionsService.setup(x => x.postPartition(app, request, version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            partitionsState.add(request).subscribe();

            expectNewPartitions(updated);
        });

        it('should update partitions if partition updated', () => {
            const updated = createPartitions('1', '2', '3');

            const request = { name: 'Regional', dimensions: [] } as any;

            partitionsService.setup(x => x.putPartition(app, oldPartitions.items[0], request, version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            partitionsState.update(oldPartitions.items[0], request).subscribe();

            expectNewPartitions(updated);

            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.once());
        });

        it('should update partitions if partition deleted', () => {
            const updated = createPartitions('1', '2', '3');

            partitionsService.setup(x => x.deletePartition(app, oldPartitions.items[0], version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            partitionsState.delete(oldPartitions.items[0]).subscribe();

            expectNewPartitions(updated);
        });

        function expectNewPartitions(updated: ReturnType<typeof createPartitions>) {
            expect(partitionsState.snapshot.partitions).toEqual(updated.items);
            expect(partitionsState.snapshot.version).toEqual(newVersion);
        }
    });
});
