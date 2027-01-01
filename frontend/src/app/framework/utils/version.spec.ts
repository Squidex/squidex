/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { versionTag, VersionTag } from './version';

describe('Version', () => {
    it('should initialize with init value', () => {
        const version = new VersionTag('1.0');

        expect(version.value).toBe('1.0');
    });

    it('should ignore prefix for equal comparison', () => {
        expect(new VersionTag('2').eq(new VersionTag('2'))).toBeTruthy();
        expect(new VersionTag('2').eq(new VersionTag('W/2'))).toBeTruthy();
        expect(new VersionTag('W/2').eq(new VersionTag('2'))).toBeTruthy();
        expect(new VersionTag('W/2').eq(new VersionTag('W/2'))).toBeTruthy();
    });

    it('should convert number to quoted version tag', () => {
        expect(versionTag(13).value).toBe('"13"');
    });

    it('should convert version 0 to quoted version tag', () => {
        expect(versionTag(0).value).toBe('"0"');
    });

    it('should return version tag unchanged', () => {
        const version = new VersionTag('W/"13"');

        expect(versionTag(version)).toBe(version);
    });
});
