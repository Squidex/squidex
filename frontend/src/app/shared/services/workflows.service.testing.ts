/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { WorkflowDto, WorkflowsDto } from '@app/shared/internal';
import { ResourceLinkDto, WorkflowStepDto, WorkflowTransitionDto } from '../model';

export function createWorkflows(...names: ReadonlyArray<string>) {
    return new WorkflowsDto({
        errors: ['Error1', 'Error2'],
        items: names.map(createWorkflow),
        _links: {
            create: new ResourceLinkDto({ method: 'POST', href: '/workflows' }),
        },
    });
}

export function createWorkflow(name: string) {
    return new WorkflowDto({
        id: `id_${name}`,
        name: `name_${name}`,
        initial: `${name}1`,
        schemaIds: [`schema_${name}`],
        steps: {
            [`${name}1`]: new WorkflowStepDto({
                transitions: {
                    [`${name}2`]: new WorkflowTransitionDto({
                        expression: 'Expression1',
                        roles: ['Role1'],
                    }),
                },
                color: `${name}1`,
                noUpdate: true,
            }),
            [`${name}2`]: new WorkflowStepDto({
                transitions: {
                    [`${name}1`]: new WorkflowTransitionDto({
                        expression: 'Expression2',
                        roles: ['Role2'],
                    }),
                },
                color: `${name}2`,
                noUpdate: true,
            }),
        },
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/workflows/${name}`,
            }),
        },
    });
}
