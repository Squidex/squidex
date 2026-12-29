/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { of, onErrorResumeNextWith, throwError } from 'rxjs';
import { IMock, It, Mock, Times } from 'typemoq';
import { createService } from '@app/framework/testing';
import { AppsState, DialogService, JobsService, JobsState } from '@app/shared/internal';
import { createJob } from '../services/jobs.service.testing';
import { TestValues } from './_test-helpers';

describe('JobsState', () => {
    const { app, appsState } = TestValues;

    const job1 = createJob(12);
    const job2 = createJob(13);

    let dialogs: IMock<DialogService>;
    let jobsService: IMock<JobsService>;
    let jobsState: JobsState;

    beforeEach(() => {
        dialogs = Mock.ofType<DialogService>();

        jobsService = Mock.ofType<JobsService>();
        jobsState = createService(JobsState, [
            { provide: AppsState, useValue: appsState.object },
            { provide: JobsService, useValue: jobsService.object },
            { provide: DialogService, useValue: dialogs.object },
        ]);
    });

    afterEach(() => {
        jobsService.verifyAll();
    });

    describe('Loading', () => {
        it('should load jobs', () => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => of({ items: [job1, job2] } as any)).verifiable();

            jobsState.load().subscribe();

            expect(jobsState.snapshot.jobs).toEqual([job1, job2]);
            expect(jobsState.snapshot.isLoaded).toBeTruthy();
            expect(jobsState.snapshot.isLoading).toBeFalsy();
            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.never());
        });

        it('should reset loading state if loading failed', () => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => throwError(() => 'Service Error'));

            jobsState.load().pipe(onErrorResumeNextWith()).subscribe();

            expect(jobsState.snapshot.isLoading).toBeFalsy();
        });

        it('should show notification on load if reload is true', () => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => of({ items: [job1, job2] } as any)).verifiable();

            jobsState.load(true, false).subscribe();

            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.once());
        });

        it('should show notification on load error if silent is false', () => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => throwError(() => 'Service Error'));

            jobsState.load(true, false).pipe(onErrorResumeNextWith()).subscribe();

            dialogs.verify(x => x.notifyError(It.isAny()), Times.once());
        });

        it('should not show notification on load error if silent is true', () => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => throwError(() => 'Service Error'));

            jobsState.load(true, true).pipe(onErrorResumeNextWith()).subscribe();

            dialogs.verify(x => x.notifyError(It.isAny()), Times.never());
        });
    });

    describe('Updates', () => {
        beforeEach(() => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => of({ items: [job1, job2] } as any)).verifiable();

            jobsState.load().subscribe();
        });

        it('should not add job to snapshot', () => {
            jobsService.setup(x => x.postBackup(app))
                .returns(() => of({})).verifiable();

            jobsState.startBackup().subscribe();

            expect(jobsState.snapshot.jobs.length).toBe(2);
            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.once());
        });

        it('should not remove job from snapshot', () => {
            jobsService.setup(x => x.deleteJob(app, job1))
                .returns(() => of({})).verifiable();

            jobsState.delete(job1).subscribe();

            expect(jobsState.snapshot.jobs.length).toBe(2);
            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.once());
        });
    });

    describe('Text Index', () => {
        const payload = { items: [], canRebuildTextIndex: true, _links: { 'create/text-index': { method: 'POST', href: '/text-index' } } };

        it('should not allow rebuild if link is missing', () => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => of({ items: [] } as any)).verifiable();

            jobsState.load().subscribe();

            const canRebuild = jobsState.canRebuildTextIndex();

            expect(canRebuild).toBeFalsy();
        });

        it('should start rebuild with resource from payload', () => {
            jobsService.setup(x => x.getJobs(app))
                .returns(() => of(payload as any)).verifiable();

            jobsService.setup(x => x.postTextIndexRebuild(app, It.isValue(payload as any)))
                .returns(() => of({})).verifiable();

            jobsState.load().subscribe();
            jobsState.rebuildTextIndex().subscribe();

            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.once());
        });
    });
});
