/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { of, onErrorResumeNextWith, throwError } from 'rxjs';
import { IMock, It, Mock, Times } from 'typemoq';
import { createService } from '@app/framework/testing';
import { AppsState, ClientsDto, ClientsService, ClientsState, CreateClientDto, DialogService, UpdateClientDto, versioned } from '@app/shared/internal';
import { createClients } from '../services/clients.service.testing';
import { TestValues } from './_test-helpers';

describe('ClientsState', () => {
    const { app, appsState, newVersion, version } = TestValues;

    const oldClients = createClients(1, 2);

    let dialogs: IMock<DialogService>;
    let clientsService: IMock<ClientsService>;
    let clientsState: ClientsState;

    beforeEach(() => {
        dialogs = Mock.ofType<DialogService>();

        clientsService = Mock.ofType<ClientsService>();
        clientsState = createService(ClientsState, [
            { provide: AppsState, useValue: appsState.object },
            { provide: ClientsService, useValue: clientsService.object },
            { provide: DialogService, useValue: dialogs.object },
        ]);
    });

    afterEach(() => {
        clientsService.verifyAll();
    });

    describe('Loading', () => {
        it('should load clients', () => {
            clientsService.setup(x => x.getClients(app))
                .returns(() => of(versioned(version, oldClients))).verifiable();

            clientsState.load().subscribe();

            expect(clientsState.snapshot.clients).toEqual(oldClients.items);
            expect(clientsState.snapshot.isLoaded).toBeTruthy();
            expect(clientsState.snapshot.isLoading).toBeFalsy();
            expect(clientsState.snapshot.version).toEqual(version);
            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.never());
        });

        it('should reset loading state if loading failed', () => {
            clientsService.setup(x => x.getClients(app))
                .returns(() => throwError(() => 'Service Error'));

            clientsState.load().pipe(onErrorResumeNextWith()).subscribe();

            expect(clientsState.snapshot.isLoading).toBeFalsy();
        });

        it('should show notification on load if reload is true', () => {
            clientsService.setup(x => x.getClients(app))
                .returns(() => of(versioned(version, oldClients))).verifiable();

            clientsState.load(true).subscribe();

            dialogs.verify(x => x.notifyInfo(It.isAnyString()), Times.once());
        });
    });

    describe('Updates', () => {
        beforeEach(() => {
            clientsService.setup(x => x.getClients(app))
                .returns(() => of(versioned(version, oldClients))).verifiable();

            clientsState.load().subscribe();
        });

        it('should update clients if client added', () => {
            const updated = createClients(1, 2, 3);

            const request = new CreateClientDto({ id: 'id3' });

            clientsService.setup(x => x.postClient(app, request, version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            clientsState.attach(request).subscribe();

            expectNewClients(updated);
        });

        it('should update clients if role updated', () => {
            const updated = createClients(1, 2, 3);

            const request = new UpdateClientDto({ role: 'Owner' });

            clientsService.setup(x => x.putClient(app, oldClients.items[0], request, version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            clientsState.update(oldClients.items[0], request).subscribe();

            expectNewClients(updated);
        });

        it('should update clients if name updated', () => {
            const updated = createClients(1, 2, 3);

            const request = new UpdateClientDto({ name: 'NewName' });

            clientsService.setup(x => x.putClient(app, oldClients.items[0], request, version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            clientsState.update(oldClients.items[0], request).subscribe();

            expectNewClients(updated);
        });

        it('should update clients if secret regenerated', () => {
            const updated = createClients(1, 2, 3);

            clientsService.setup(x => x.putClientSecret(app, oldClients.items[0], version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            clientsState.regenerateSecret(oldClients.items[0]).subscribe();

            expectNewClients(updated);
        });

        it('should update clients if client revoked', () => {
            const updated = createClients(1, 2, 3);

            clientsService.setup(x => x.deleteClient(app, oldClients.items[0], version))
                .returns(() => of(versioned(newVersion, updated))).verifiable();

            clientsState.revoke(oldClients.items[0]).subscribe();

            expectNewClients(updated);
        });

        function expectNewClients(updated: ClientsDto) {
            expect(clientsState.snapshot.clients).toEqual(updated.items);
            expect(clientsState.snapshot.version).toEqual(newVersion);
        }
    });
});
