/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { TestBed } from '@angular/core/testing';
import { ActivatedRoute } from '@angular/router';
import { NEVER, of } from 'rxjs';
import { IMock, It, Mock, Times } from 'typemoq';
import { AppsState, HistoryService, MessageBus, SchemasState, TeamsState } from '@app/shared/internal';
import { HistoryComponent } from './history.component';

describe('HistoryComponent', () => {
    let historyService: IMock<HistoryService>;

    beforeEach(() => {
        historyService = Mock.ofType<HistoryService>();
        historyService.setup(x => x.getHistory(It.isAny(), It.isAny()))
            .returns(() => of([]));
        historyService.setup(x => x.getHistoryForTeam(It.isAny(), It.isAny()))
            .returns(() => of([]));
    });

    it('should load history of the app for the channel of the route', async () => {
        configure({ appName: 'my-app' }, {});

        await createComponent();

        historyService.verify(x => x.getHistory('my-app', 'schemas.schema1.contents.content1'), Times.once());
    });

    it('should load history of the team for the channel of the route', async () => {
        configure({}, { teamId: 'team1' });

        await createComponent();

        historyService.verify(x => x.getHistoryForTeam('team1', 'schemas.schema1.contents.content1'), Times.once());
    });

    function configure(appsState: any, teamsState: any) {
        const route = {
            snapshot: {
                data: { channel: 'schemas.{schemaId}.contents.{contentId}' },
                params: { contentId: 'content1' },
                parent: null,
            },
        };

        TestBed.configureTestingModule({
            providers: [
                { provide: ActivatedRoute, useValue: route },
                { provide: AppsState, useValue: appsState },
                { provide: HistoryService, useValue: historyService.object },
                { provide: MessageBus, useValue: { of: () => NEVER } },
                { provide: SchemasState, useValue: { snapshot: { selectedSchema: { id: 'schema1' } } } },
                { provide: TeamsState, useValue: teamsState },
            ],
        });
    }

    async function createComponent() {
        const component = TestBed.runInInjectionContext(() => new HistoryComponent());

        TestBed.tick();

        await new Promise(resolve => setTimeout(resolve, 10));

        return component;
    }
});
