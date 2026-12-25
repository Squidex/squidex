/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */
import { IMock, It, Mock, Times } from 'typemoq';
import { createService } from '@app/framework/testing';
import { AuthService, AutoSaveService, LocalStoreService, Profile } from '@app/shared/internal';

describe('AutoSaveService', () => {
    let authService: IMock<AuthService>;
    let localStore: IMock<LocalStoreService>;

    let autoSaveService: AutoSaveService;

    beforeEach(() => {
        authService = Mock.ofType<AuthService>();
        authService.setup(x => x.user)
            .returns(() => new Profile({ profile: { sub: 'me' } } as any));

        localStore = Mock.ofType<LocalStoreService>();

        autoSaveService = createService(AutoSaveService, [
            { provide: AuthService, useValue: authService.object },
            { provide: LocalStoreService, useValue: localStore.object },
        ]);
    });

    it('should remove unsaved created content', () => {
        autoSaveService.remove({ schemaId: '1', schemaVersion: 2 });

        localStore.verify(x => x.remove('autosave.1-2.user.me'), Times.once());
    });

    it('should remove unsaved edited content', () => {
        autoSaveService.remove({ schemaId: '1', schemaVersion: 2, contentId: '3' });

        localStore.verify(x => x.remove('autosave.1-2.3.user.me'), Times.once());
    });

    it('should not remove content if key is not defined', () => {
        autoSaveService.remove(null!);

        localStore.verify(x => x.remove(It.isAnyString()), Times.never());
    });

    it('should save unsaved created content', () => {
        autoSaveService.set({ schemaId: '1', schemaVersion: 2 }, { text: 'Hello' });

        localStore.verify(x => x.set('autosave.1-2.user.me', '{"text":"Hello"}'), Times.once());
    });

    it('should save unsaved edited content', () => {
        autoSaveService.set({ schemaId: '1', schemaVersion: 2, contentId: '3' }, { text: 'Hello' });

        localStore.verify(x => x.set('autosave.1-2.3.user.me', '{"text":"Hello"}'), Times.once());
    });

    it('should not save content if key is not defined', () => {
        autoSaveService.set(null!, { text: 'Hello' });

        localStore.verify(x => x.set(It.isAnyString(), It.isAnyString()), Times.never());
    });

    it('should not save content if content is not defined', () => {
        autoSaveService.set({ schemaId: '1', schemaVersion: 2 }, null!);

        localStore.verify(x => x.set(It.isAnyString(), It.isAnyString()), Times.never());
    });

    it('should not save content if user is not signed in', () => {
        authService.reset();
        authService.setup(x => x.user)
            .returns(() => null);

        autoSaveService.set({ schemaId: '1', schemaVersion: 2 }, { text: 'Hello' });

        localStore.verify(x => x.set(It.isAnyString(), It.isAnyString()), Times.never());
    });

    it('should get unsaved created content and delete', () => {
        localStore.setup(x => x.get('autosave.1-2.user.me'))
            .returns(() => '{"text":"Hello"}');

        const key = { schemaId: '1', schemaVersion: 2 };

        const content = autoSaveService.fetch(key);

        expect(content).toEqual({ text: 'Hello' });
        localStore.verify(x => x.remove('autosave.1-2.user.me'), Times.once());
    });

    it('should get unsaved edited content and remove', () => {
        localStore.setup(x => x.get('autosave.1-2.3.user.me'))
            .returns(() => '{"text":"Hello"}');

        const key = { schemaId: '1', schemaVersion: 2, contentId: '3' };

        const content = autoSaveService.fetch(key);

        expect(content).toEqual({ text: 'Hello' });
        localStore.verify(x => x.remove('autosave.1-2.3.user.me'), Times.once());
    });

    it('should not get unsaved content of other user', () => {
        localStore.setup(x => x.get('autosave.1-2.3.user.other'))
            .returns(() => '{"text":"Hello"}');

        const key = { schemaId: '1', schemaVersion: 2, contentId: '3' };

        const content = autoSaveService.fetch(key);

        expect(content).toBeNull();
    });

    it('should not get unsaved content without user and remove it', () => {
        localStore.setup(x => x.get('autosave.1-2.3'))
            .returns(() => '{"text":"Hello"}');

        const key = { schemaId: '1', schemaVersion: 2, contentId: '3' };

        const content = autoSaveService.fetch(key);

        expect(content).toBeNull();
        localStore.verify(x => x.remove('autosave.1-2.3'), Times.once());
    });

    it('should not get content if key is not defined', () => {
        autoSaveService.remove(null!);

        const content = autoSaveService.fetch(null!);

        expect(content).toBeNull();
        localStore.verify(x => x.get(It.isAnyString()), Times.never());
    });
});
