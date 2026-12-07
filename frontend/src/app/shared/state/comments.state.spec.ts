/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { signal } from '@angular/core';
import { IMock, It, Mock } from 'typemoq';
import * as Y from 'yjs';
import { createService } from '@app/framework/testing';
import { CollaborationService, SharedArray } from '../internal';
import { Comment, CommentsState } from './comments.state';

describe('CommentsState', () => {
    let collaborationSevice: IMock<CollaborationService>;
    let commentsState: CommentsState;
    let sharedArray: SharedArray<Comment>;

    beforeEach(() => {
        const yDoc = new Y.Doc();
        const yArray = yDoc.getArray<Comment>();

        sharedArray = new SharedArray<Comment>(yDoc, yArray);

        collaborationSevice = Mock.ofType<CollaborationService>();
        collaborationSevice.setup(x => x.getArray<Comment>(It.isAnyString()))
            .returns(() => signal(sharedArray));

        commentsState = createService(CommentsState, [
            { provide: CollaborationService, useValue: collaborationSevice.object },
        ]);
    });

    it('should get total items', () => {
        sharedArray.add({} as any);
        sharedArray.add({} as any);

        const items = commentsState.items();

        expect(items.length).toEqual(2);
    });

    it('should get unread items count', () => {
        sharedArray.add({} as any);
        sharedArray.add({} as any);
        sharedArray.add({ isRead: true } as any);

        const unreadCount = commentsState.unreadCount();

        expect(unreadCount).toEqual(2);
    });

    it('should add comment', () => {
        const comment = { user: 'me', text: 'My Text', url: '/url/to/comment' };

        commentsState.create(comment.user, comment.text, comment.url);

        const items = commentsState.items();

        expect(items.length).toEqual(1);
        expect(items[0].text).toEqual(comment.text);
        expect(items[0].url).toEqual(comment.url);
        expect(items[0].user).toEqual(comment.user);
        expect(items[0].id).toBeDefined();
        expect(items[0].time).toBeDefined();
    });

    it('should update comment', () => {
        const comment = { user: 'me', text: 'My Text', url: '/url/to/comment' };

        sharedArray.add({} as any);

        commentsState.update({ comment: commentsState.items()[0], index: 0 }, comment);

        const items = commentsState.items();

        expect(items.length).toEqual(1);
        expect(items[0].text).toEqual(comment.text);
        expect(items[0].url).toEqual(comment.url);
        expect(items[0].user).toEqual(comment.user);
    });

    it('should update comment by id if index has changed', () => {
        sharedArray.add({ id: '1', text: 'Text1' } as any);
        sharedArray.add({ id: '2', text: 'Text2' } as any);

        const rendered = { comment: commentsState.items()[1], index: 1 };

        // Another user removes a comment before the update.
        sharedArray.remove(0);

        commentsState.update(rendered, { text: 'Updated' });

        const items = commentsState.items();

        expect(items.map(x => [x.id, x.text])).toEqual([['2', 'Updated']]);
    });

    it('should not update comment if it has been removed', () => {
        sharedArray.add({ id: '1', text: 'Text1' } as any);
        sharedArray.add({ id: '2', text: 'Text2' } as any);

        const rendered = { comment: commentsState.items()[0], index: 0 };

        sharedArray.remove(0);

        commentsState.update(rendered, { text: 'Updated' });

        const items = commentsState.items();

        expect(items.map(x => [x.id, x.text])).toEqual([['2', 'Text2']]);
    });

    it('should remove comment by id if index has changed', () => {
        sharedArray.add({ id: '1' } as any);
        sharedArray.add({ id: '2' } as any);
        sharedArray.add({ id: '3' } as any);

        const rendered = { comment: commentsState.items()[2], index: 2 };

        sharedArray.remove(0);

        commentsState.remove(rendered);

        const items = commentsState.items();

        expect(items.map(x => x.id)).toEqual(['2']);
    });

    it('should not remove other comment if comment has been removed', () => {
        sharedArray.add({ id: '1' } as any);
        sharedArray.add({ id: '2' } as any);

        const rendered = { comment: commentsState.items()[0], index: 0 };

        sharedArray.remove(0);

        commentsState.remove(rendered);

        const items = commentsState.items();

        expect(items.map(x => x.id)).toEqual(['2']);
    });

    it('should prune comments', () => {
        sharedArray.add({ id: '1' } as any);
        sharedArray.add({ id: '2' } as any);
        sharedArray.add({ id: '3' } as any);
        sharedArray.add({ id: '4' } as any);

        commentsState.prune(2);

        const items = commentsState.items();

        expect(items.map(x => x.id)).toEqual(['3', '4']);
    });

    it('should not prune comments if max not reached', () => {
        sharedArray.add({ id: '1' } as any);
        sharedArray.add({ id: '2' } as any);
        sharedArray.add({ id: '3' } as any);
        sharedArray.add({ id: '4' } as any);

        commentsState.prune(4);

        const items = commentsState.items();

        expect(items.map(x => x.id)).toEqual(['1', '2', '3', '4']);
    });

    it('should mark comments as read', () => {
        sharedArray.add({ id: '1' } as any);
        sharedArray.add({ id: '2' } as any);
        sharedArray.add({ id: '3' } as any);
        sharedArray.add({ id: '4' } as any);

        commentsState.markRead();

        const items = commentsState.items();

        expect(items.map(x => x.isRead)).toEqual([true, true, true, true]);
    });

    it('should mark only unread comments as read', () => {
        sharedArray.add({ id: '1', isRead: true } as any);
        sharedArray.add({ id: '2' } as any);

        commentsState.markRead();

        const items = commentsState.items();

        expect(items.map(x => x.id)).toEqual(['1', '2']);
        expect(items.map(x => x.isRead)).toEqual([true, true]);
    });

    it('should update annotations', () => {
        sharedArray.add({ id: '1', editorId: '1', from: 11, to: 12 } as any);
        sharedArray.add({ id: '2', editorId: '2' } as any);

        commentsState.updateAnnotations('2', [{ id: '2', from: 13, to: 52 }]);

        const items = commentsState.items();

        expect(items).toEqual([
            { id: '1', editorId: '1', from: 11, to: 12 } as any,
            { id: '2', editorId: '2', from: 13, to: 52 } as any,
        ]);
    });

    it('should unset annotations', () => {
        sharedArray.add({ editorId: '1', id: '1', from: 13, to: 52 } as any);
        sharedArray.add({ editorId: '1', id: '2' } as any);

        commentsState.updateAnnotations('1', [{ id: '2', from: 13, to: 52 }]);

        const items = commentsState.items();

        expect(items).toEqual([
            { id: '1' } as any,
            { id: '2', editorId: '1', from: 13, to: 52 } as any,
        ]);
    });

    it('should get annotations', () => {
        sharedArray.add({ editorId: '1', id: '1', from: 11, to: 12 } as any);
        sharedArray.add({ editorId: '2', id: '2', from: 21, to: 22 } as any);

        const items = commentsState.getAnnotations('2');

        expect(items).toEqual([
            { editorId: '2', id: '2', from: 21, to: 22 } as any,
        ]);
    });

    it('should get empty annotations', () => {
        sharedArray.add({ editorId: '1', id: '1', from: 11, to: 12 } as any);
        sharedArray.add({ editorId: '2', id: '2', from: 21, to: 22 } as any);

        const items = commentsState.getAnnotations(undefined);

        expect(items).toEqual([]);
    });

    it('should get grouped comments', () => {
        sharedArray.add({ id: '1' } as any);
        sharedArray.add({ id: '2' } as any);
        sharedArray.add({ id: '3', replyTo: '5' } as any);
        sharedArray.add({ id: '4', replyTo: '2' } as any);

        const items = commentsState.groupedComments();

        expect(items).toEqual([
            {
                id: '1',
                index: 0,
                comment: {
                    id: '1',
                } as any as Comment,
                replies: [],
            }, {
                id: '2',
                index: 1,
                comment: {
                    id: '2',
                } as any as Comment,
                replies: [
                    {
                        id: '4',
                        index: 3,
                        comment: {
                            id: '4',
                            replyTo: '2',
                        } as any as Comment,
                        replies: [],
                    },
                ],
            },
        ]);
    });

    it('should get grouped comments without resolved', () => {
        sharedArray.add({ id: '1', isResolved: true  } as any);
        sharedArray.add({ id: '2'} as any);
        sharedArray.add({ id: '3', replyTo: '5' } as any);
        sharedArray.add({ id: '4', replyTo: '2' } as any);

        const items = commentsState.groupedUnresolvedComments();

        expect(items).toEqual([
            {
                id: '2',
                index: 1,
                comment: {
                    id: '2',
                } as any as Comment,
                replies: [
                    {
                        id: '4',
                        index: 3,
                        comment: {
                            id: '4',
                            replyTo: '2',
                        } as any as Comment,
                        replies: [],
                    },
                ],
            },
        ]);
    });
});
