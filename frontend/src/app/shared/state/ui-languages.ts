/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

type UILanguage = { iso2Code: string; localName: string };

export namespace UILanguages {
    export const ALL: ReadonlyArray<UILanguage> = [{
        iso2Code: 'en',
        localName: 'English',
    }, {
        iso2Code: 'fr',
        localName: 'Français',
    }, {
        iso2Code: 'nl',
        localName: 'Nederlands',
    }, {
        iso2Code: 'it',
        localName: 'Italiano',
    }, {
        iso2Code: 'zh',
        localName: '简体中文',
    }, {
        iso2Code: 'zh-TW',
        localName: '繁體中文',
    }, {
        iso2Code: 'pt',
        localName: 'Portuguese',
    }, {
        iso2Code: 'de',
        localName: 'Deutsch',
    }, {
        iso2Code: 'pl',
        localName: 'Polski',
    }, {
        iso2Code: 'ja',
        localName: '日本語',
    }];
}
