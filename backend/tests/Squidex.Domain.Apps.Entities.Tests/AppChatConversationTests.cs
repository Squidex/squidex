// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Domain.Apps.Entities;

public class AppChatConversationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Should_not_scope_empty_conversation_id(string? conversationId)
    {
        var result = AppChatConversation.ScopeId(conversationId, "user1");

        Assert.Equal(conversationId, result);
    }

    [Fact]
    public void Should_keep_conversation_id_if_it_is_the_id_of_the_owner()
    {
        var result = AppChatConversation.ScopeId("user1", "user1");

        Assert.Equal("user1", result);
    }

    [Fact]
    public void Should_scope_conversation_id_to_owner()
    {
        var result = AppChatConversation.ScopeId("conversation1", "user1");

        Assert.Equal("user1/conversation1", result);
    }

    [Fact]
    public void Should_scope_id_of_other_user_to_owner()
    {
        var result = AppChatConversation.ScopeId("user2", "user1");

        Assert.Equal("user1/user2", result);
    }

    [Fact]
    public void Should_scope_conversation_id_to_anonymous_if_owner_not_defined()
    {
        var result = AppChatConversation.ScopeId("conversation1", null);

        Assert.Equal("anonymous/conversation1", result);
    }
}
