// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Net.WebSockets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Squidex.Web.Pipeline;

public class AccessTokenQueryMiddlewareTests
{
    private readonly IHttpWebSocketFeature webSocketFeature = A.Fake<IHttpWebSocketFeature>();
    private readonly DefaultHttpContext httpContext = new DefaultHttpContext();
    private readonly AccessTokenQueryMiddleware sut = new AccessTokenQueryMiddleware(x => Task.CompletedTask);

    [Fact]
    public async Task Should_use_token_from_query()
    {
        httpContext.Request.QueryString = new QueryString("?access_token=token1");

        await sut.InvokeAsync(httpContext);

        Assert.Equal("Bearer token1", httpContext.Request.Headers.Authorization);
    }

    [Fact]
    public async Task Should_use_token_from_web_socket_protocols_and_select_protocol()
    {
        SetupWebSocket("access_token, token1");

        await sut.InvokeAsync(httpContext);
        await httpContext.WebSockets.AcceptWebSocketAsync();

        Assert.Equal("Bearer token1", httpContext.Request.Headers.Authorization);

        A.CallTo(() => webSocketFeature.AcceptAsync(A<WebSocketAcceptContext>.That.Matches(x => x.SubProtocol == "access_token")))
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_not_change_accept_context_of_caller()
    {
        SetupWebSocket("access_token, token1");

        var acceptContext = new WebSocketAcceptContext();

        await sut.InvokeAsync(httpContext);
        await httpContext.WebSockets.AcceptWebSocketAsync(acceptContext);

        Assert.Null(acceptContext.SubProtocol);
    }

    [Fact]
    public async Task Should_not_change_other_web_socket_protocols()
    {
        SetupWebSocket("graphql-transport-ws");

        await sut.InvokeAsync(httpContext);

        Assert.False(httpContext.Request.Headers.ContainsKey("Authorization"));
        Assert.Same(webSocketFeature, httpContext.Features.Get<IHttpWebSocketFeature>());
    }

    [Fact]
    public async Task Should_not_use_protocols_for_normal_requests()
    {
        httpContext.Request.Headers.SecWebSocketProtocol = "access_token, token1";

        await sut.InvokeAsync(httpContext);

        Assert.False(httpContext.Request.Headers.ContainsKey("Authorization"));
    }

    private void SetupWebSocket(string protocols)
    {
        A.CallTo(() => webSocketFeature.IsWebSocketRequest)
            .Returns(true);

        A.CallTo(() => webSocketFeature.AcceptAsync(A<WebSocketAcceptContext>._))
            .Returns(A.Fake<WebSocket>());

        httpContext.Features.Set(webSocketFeature);
        httpContext.Request.Headers.SecWebSocketProtocol = protocols;
    }
}
