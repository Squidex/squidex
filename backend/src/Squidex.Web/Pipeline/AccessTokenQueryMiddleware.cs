// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Net.WebSockets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;

namespace Squidex.Web.Pipeline;

public sealed class AccessTokenQueryMiddleware(RequestDelegate next)
{
    private const string TokenName = "access_token";

    public Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;

        if (HasNoAuthHeader(request) && request.Query.TryGetValue(TokenName, out var token))
        {
            request.Headers[HeaderNames.Authorization] = $"Bearer {token}";
        }

        UseTokenFromProtocols(context);

        return next(context);
    }

    private static void UseTokenFromProtocols(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            return;
        }

        // Browsers cannot set headers for web sockets, therefore the token is the second protocol: [access_token, TOKEN]
        var protocols = context.WebSockets.WebSocketRequestedProtocols;

        if (protocols.Count != 2 || protocols[0] != TokenName)
        {
            return;
        }

        if (HasNoAuthHeader(context.Request))
        {
            context.Request.Headers[HeaderNames.Authorization] = $"Bearer {protocols[1]}";
        }

        var feature = context.Features.Get<IHttpWebSocketFeature>();

        if (feature != null)
        {
            context.Features.Set<IHttpWebSocketFeature>(new TokenWebSocketFeature(feature));
        }
    }

    private static bool HasNoAuthHeader(HttpRequest request)
    {
        return string.IsNullOrWhiteSpace(request.Headers[HeaderNames.Authorization]);
    }

    private sealed class TokenWebSocketFeature(IHttpWebSocketFeature inner) : IHttpWebSocketFeature
    {
        public bool IsWebSocketRequest => inner.IsWebSocketRequest;

        public Task<WebSocket> AcceptAsync(WebSocketAcceptContext context)
        {
            // Browsers close the connection if the server does not select one of the requested protocols.
            // The default context is shared between all requests, therefore it must not be changed.
            var tokenContext = new WebSocketAcceptContext
            {
                DangerousEnableCompression = context.DangerousEnableCompression,
                DisableServerContextTakeover = context.DisableServerContextTakeover,
                KeepAliveInterval = context.KeepAliveInterval,
                KeepAliveTimeout = context.KeepAliveTimeout,
                ServerMaxWindowBits = context.ServerMaxWindowBits,
                SubProtocol = context.SubProtocol ?? TokenName,
            };

            return inner.AcceptAsync(tokenContext);
        }
    }
}
