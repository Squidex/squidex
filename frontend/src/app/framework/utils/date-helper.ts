/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { enUS, it, ja, Locale, nl, zhCN, zhTW } from 'date-fns/locale';

export namespace DateHelper {
    let locale: string | null;

    export const FNSLOCALES = {
        en: enUS,
        it,
        ja,
        nl,
        zh: zhCN,
        'zh-TW': zhTW,
    };

    export function setlocale(code: string | null) {
        locale = code;
    }

    export function getLocale() {
        return locale || 'en';
    }

    export function getUTCDate(date: Date) {
        return new Date(date.getTime() + date.getTimezoneOffset() * 60 * 1000);
    }

    export function getLocalDate(date: Date) {
        return new Date(date.getTime() - date.getTimezoneOffset() * 60 * 1000);
    }

    export function getFnsLocale(): Locale {
        return (DateHelper.FNSLOCALES as any)[DateHelper.getLocale()] || enUS;
    }
}
