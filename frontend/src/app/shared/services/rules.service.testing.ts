/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { ContentChangedRuleTriggerDto, DateTime, DynamicFlowDefinitionDto, DynamicRuleDto, FlowDefinitionDto, FlowExecutionStateDto, ResourceLinkDto, RuleEventDto, SimulatedRuleEventDto } from '@app/shared/internal';

export function createRule(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new DynamicRuleDto({
        id: `id${id}`,
        created: DateTime.parseISO(buildDate(id, 10)),
        createdBy: `creator${id}`,
        flow: new DynamicFlowDefinitionDto(),
        isEnabled: id % 2 === 0,
        lastModified: DateTime.parseISO(buildDate(id, 20)),
        lastModifiedBy: `modifier${id}`,
        name: `rule-name${key}`,
        numFailed: id * 4,
        numSucceeded: id * 3,
        trigger: new ContentChangedRuleTriggerDto(),
        action: {
            param3: 3,
            param4: 4,
            actionType: `rule-action${key}`,
        } as any,
        version: id,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/rules/${id}`,
            }),
        },
    });
}

export function createRuleEvent(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new RuleEventDto({
        id: `id${id}`,
        flowState: new FlowExecutionStateDto({
            completed: DateTime.parseISO(buildDate(id, 20)),
            context: {},
            created: DateTime.parseISO(buildDate(id, 10)),
            description: 'Description',
            definition: new FlowDefinitionDto({
                steps: {},
                initialStepId: '0',
            }),
            nextStepId: '1',
            status: `Failed${key}` as any,
            steps: {},
        }),
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/rules/events/${id}`,
            }),
        },
    });
}

export function createSimulatedRuleEvent(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new SimulatedRuleEventDto({
        eventId: `id${key}`,
        eventName: `name${key}`,
        event: { value: 'simple' },
        flowState: new FlowExecutionStateDto({
            completed: DateTime.parseISO(buildDate(id, 20)),
            context: {},
            created: DateTime.parseISO(buildDate(id, 10)),
            description: 'Description',
            definition: new FlowDefinitionDto({
                steps: {},
                initialStepId: '0',
            }),
            nextStepId: '1',
            status: `Failed${key}` as any,
            steps: {},
        }),
        skipReasons: [`reason${key}` as any],
        uniqueId: `unique-id${key}`,
    });
}

export function buildDate(id: number, add = 0) {
    return `${(id % 1000) + 2000 + add}-12-11T10:09:08Z`;
}
