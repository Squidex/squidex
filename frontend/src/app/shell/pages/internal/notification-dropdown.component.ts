/*
 * Squidex Headless CMS
 *
 * @license
 * Copyright (c) Squidex UG (haftungsbeschränkt). All rights reserved.
 */

import { Component, effect, inject, untracked } from '@angular/core';
import { AuthService, CollaborationService, CommentComponent, CommentsState, dialog, DropdownMenuComponent, ModalDirective, ModalPlacementDirective, TranslatePipe } from '@app/shared';

@Component({
    selector: 'sqx-notification-dropdown',
    styleUrls: ['./notification-dropdown.component.scss'],
    templateUrl: './notification-dropdown.component.html',
    providers: [
        CollaborationService,
        CommentsState,
    ],
    imports: [
        CommentComponent,
        DropdownMenuComponent,
        ModalDirective,
        ModalPlacementDirective,
        TranslatePipe,
    ],
})
export class NotificationDropdownComponent {
    private readonly authService = inject(AuthService);
    private readonly collaboration = inject(CollaborationService);
    protected readonly commentsState = inject(CommentsState);
    protected readonly commentUser = this.authService.user!.token;

    protected readonly modalMenu = dialog.modal();

    constructor() {
        this.collaboration.connect('users/collaboration');

        effect(() => {
            this.modalMenu.isOpen();

            untracked(() => {
                this.commentsState.prune(100);
                this.commentsState.markRead();
            });
        });
    }
}
