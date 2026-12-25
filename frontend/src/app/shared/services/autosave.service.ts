/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { inject, Service } from '@angular/core';
import { LocalStoreService, Version } from '@app/framework';
import { AuthService } from './auth.service';

export declare type AutoSaveKey = { schemaId: string; schemaVersion: Version; contentId?: string };

@Service()
export class AutoSaveService {
    private readonly authService = inject(AuthService);
    private readonly localStore = inject(LocalStoreService);

    public fetch(key: AutoSaveKey): {} | null {
        if (!key) {
            return null;
        }

        // Older versions did not store the user, so these values could belong to another user of the same browser.
        this.localStore.remove(getKey(key));

        const userKey = this.getUserKey(key);
        if (!userKey) {
            return null;
        }

        const value = this.localStore.get(userKey);
        if (value) {
            this.localStore.remove(userKey);

            return JSON.parse(value);
        }

        return null;
    }

    public set(key: AutoSaveKey, content: {}) {
        if (!key || !content) {
            return;
        }

        const userKey = this.getUserKey(key);
        if (!userKey) {
            return;
        }

        const json = JSON.stringify(content);

        this.localStore.set(userKey, json);
    }

    public remove(key: AutoSaveKey) {
        if (!key) {
            return;
        }

        const userKey = this.getUserKey(key);
        if (!userKey) {
            return;
        }

        this.localStore.remove(userKey);
    }

    private getUserKey(key: AutoSaveKey) {
        // Unsaved changes must never be restored for another user that signs in to the same browser.
        const userId = this.authService.user?.id;
        if (!userId) {
            return null;
        }

        return `${getKey(key)}.user.${userId}`;
    }
}

function getKey(key: AutoSaveKey) {
    const { schemaId, schemaVersion } = key;

    let contentId = key.contentId;

    if (!contentId) {
        contentId = '';
    } else {
        contentId = `.${contentId}`;
    }

    return `autosave.${schemaId}-${schemaVersion}${contentId}`;
}
