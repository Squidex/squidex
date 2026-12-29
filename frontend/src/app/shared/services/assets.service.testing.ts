/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { AssetDto, AssetFolderDto, DateTime, MathHelper } from '@app/shared/internal';
import { AssetMetaDto, ResourceLinkDto } from './../model';

export function createAsset(
    id: number,
    tags?: string[],
    suffix = '',
    parentId?: string,
    isDuplicate = true,
) {
    parentId = parentId || MathHelper.EMPTY_GUID;

    const key = `${id}${suffix}`;

    return new AssetDto({
        id: `id${id}`,
        created: DateTime.parseISO(buildDate(id, 10)),
        createdBy: `creator${id}`,
        fileHash: `My Hash${key}`,
        fileName: `My Name${key}.png`,
        fileSize: id * 2,
        fileType: 'png',
        fileVersion: id * 4,
        isImage: false,
        isProtected: true,
        lastModified: DateTime.parseISO(buildDate(id, 20)),
        lastModifiedBy: `modifier${id}`,
        mimeType: 'image/png',
        metadataText: `my-metadata${key}`,
        metadata: {
            pixelWidth: id * 3,
            pixelHeight: id * 5,
        },
        parentId,
        slug: `my-name${key}.png`,
        tags: tags || ['tag1', 'tag2'],
        type: `my-type${key}` as any,
        version: id,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/assets/${id}`,
            }),
        },
        _meta: new AssetMetaDto({
            isDuplicate: isDuplicate ? 'true' : 'false',
        }),
    });
}

export function createAssetFolder(id: number, suffix = '', parentId?: string) {
    parentId = parentId || MathHelper.EMPTY_GUID;

    const key = `${id}${suffix}`;

    return new AssetFolderDto({
        id: `id${id}`,
        folderName: `My Folder${key}`,
        parentId,
        version: id,
        _links: {
            update: new ResourceLinkDto({
                method: 'PUT',
                href: `/assets/folders/${id}`,
            }),
        },
    });
}

export function buildDate(id: number, add = 0) {
    return `${(id % 1000) + 2000 + add}-12-11T10:09:08Z`;
}
