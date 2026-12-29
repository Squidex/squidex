/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { ArrayFieldPropertiesDto, AssetsFieldPropertiesDto, BooleanFieldPropertiesDto, ComponentFieldPropertiesDto, ComponentsFieldPropertiesDto, DateTime, DateTimeFieldPropertiesDto, FieldDto, FieldRuleDto, GeolocationFieldPropertiesDto, JsonFieldPropertiesDto, NestedFieldDto, NumberFieldPropertiesDto, ReferencesFieldPropertiesDto, ResourceLinkDto, SchemaDto, SchemaPropertiesDto, SchemaScriptsDto, StringFieldPropertiesDto, TagsFieldPropertiesDto } from '@app/shared/internal';

function createSchemaProperties(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new SchemaPropertiesDto({
        label: `label${key}`,
        contentsSidebarUrl: `url/to/contents/${key}`,
        contentSidebarUrl: `url/to/content/${key}`,
        contentEditorUrl: `url/to/editor/${key}`,
        contentsListUrl: `url/to/list/${key}`,
        tags: [`tags${key}`],
        validateOnPublish: id % 2 === 1,
        hints: `hints${key}`,
    });
}

export function createSchema(id: number, suffix = '') {
    const key = `${id}${suffix}`;

    return new SchemaDto({
        id: `id${id}`,
        category: `schema-category${key}`,
        created: DateTime.parseISO(buildDate(id, 10)),
        createdBy: `creator${id}`,
        isPublished: id % 3 === 0,
        isSingleton: false,
        lastModified: DateTime.parseISO(buildDate(id, 20)),
        lastModifiedBy: `modifier${id}`,
        name: `schema-name${key}`,
        previewUrls: {
            Default: 'url',
        },
        properties: createSchemaProperties(id, suffix),
        type: id % 2 === 0 ? 'Default' : 'Singleton',
        version: id + suffix.length,
        fields: [
            new FieldDto({
                fieldId: 11,
                name: 'field11',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new ArrayFieldPropertiesDto(),
                nested: [
                    new NestedFieldDto({
                        fieldId: 101,
                        name: 'field101',
                        isLocked: true,
                        isHidden: true,
                        isDisabled: true,
                        properties: new StringFieldPropertiesDto(),
                        _links: {},
                    }),
                    new NestedFieldDto({
                        fieldId: 102,
                        name: 'field102',
                        isLocked: true,
                        isHidden: true,
                        isDisabled: true,
                        properties: new NumberFieldPropertiesDto(),
                        _links: {},
                    }),
                ],
                _links: {},
            }),
            new FieldDto({
                fieldId: 12,
                name: 'field12',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new AssetsFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 13,
                name: 'field13',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new BooleanFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 14,
                name: 'field14',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new ComponentFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 15,
                name: 'field15',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new ComponentsFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 16,
                name: 'field16',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new DateTimeFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 17,
                name: 'field17',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new GeolocationFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 18,
                name: 'field18',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new JsonFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 19,
                name: 'field19',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new NumberFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 20,
                name: 'field20',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new ReferencesFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 21,
                name: 'field21',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new StringFieldPropertiesDto(),
                _links: {},
            }),
            new FieldDto({
                fieldId: 22,
                name: 'field22',
                isLocked: true,
                isHidden: true,
                isDisabled: true,
                partitioning: 'language',
                properties: new TagsFieldPropertiesDto(),
                _links: {},
            }),
        ],
        fieldsInLists: ['field1'],
        fieldsInReferences: ['field1'],
        fieldRules: [
            new FieldRuleDto({
                field: 'field1',
                action: 'Hide',
                condition: 'a === 2',
            }),
        ],
        scripts: new SchemaScriptsDto({
            query: '<script-query>',
            create: '<script-create>',
            change: '<script-change>',
            delete: '<script-delete>',
            update: '<script-update>',
        }),
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/schemas/${id}`,
            }),
        },
    });
}

export function buildDate(id: number, add = 0) {
    return `${(id % 1000) + 2000 + add}-12-11T10:09:08Z`;
}
