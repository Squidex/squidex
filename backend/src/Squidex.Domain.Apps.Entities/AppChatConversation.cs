// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Domain.Apps.Entities;

public static class AppChatConversation
{
    private const string AnonymousOwner = "anonymous";

    public static string? ScopeId(string? conversationId, string? ownerId)
    {
        if (string.IsNullOrWhiteSpace(conversationId))
        {
            return conversationId;
        }

        // Anonymous callers share the same identity, because they cannot be distinguished.
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            ownerId = AnonymousOwner;
        }

        // The chat menu uses the user ID as conversation ID. Keep it, so that the existing history stays available.
        if (string.Equals(conversationId, ownerId, StringComparison.Ordinal))
        {
            return conversationId;
        }

        // Conversations are only stored by ID, therefore the ID must contain the owner to hide it from other users.
        return $"{ownerId}/{conversationId}";
    }
}
