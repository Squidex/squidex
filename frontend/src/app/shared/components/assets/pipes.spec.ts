/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { IMock, Mock } from 'typemoq';
import { ApiUrlConfig, AssetDto, AuthService, Profile, ResourceLinkDto } from '@app/shared/internal';
import { AssetPreviewUrlPipe } from './pipes';

describe('AssetPreviewUrlPipe', () => {
    const apiUrl = new ApiUrlConfig('http://service/p/');

    const asset = new AssetDto({
        version: 1,
        _links: {
            content: new ResourceLinkDto({ method: 'GET', href: '/assets/my-app/1' }),
        },
    } as any);

    let authService: IMock<AuthService>;

    beforeEach(() => {
        authService = Mock.ofType<AuthService>();
        authService.setup(x => x.user)
            .returns(() => new Profile({ access_token: 'token1', profile: {} } as any));
    });

    it('should add access token to url by default', () => {
        const actual = new AssetPreviewUrlPipe(apiUrl, authService.object).transform(asset);

        expect(actual).toContain('access_token=token1');
    });

    it('should not add access token to url if disabled', () => {
        const actual = new AssetPreviewUrlPipe(apiUrl, authService.object).transform(asset, false);

        expect(actual).not.toContain('access_token');
        expect(actual).toContain('version=1');
    });

    it('should not add access token to url if not logged in', () => {
        const authServiceEmpty = Mock.ofType<AuthService>();

        const actual = new AssetPreviewUrlPipe(apiUrl, authServiceEmpty.object).transform(asset);

        expect(actual).not.toContain('access_token');
    });
});
