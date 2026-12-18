// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Elasticsearch.Net;

namespace Squidex.Extensions.Actions.ElasticSearch;

internal sealed class ElasticSearchConnection(IHttpMessageHandlerFactory handlerFactory) : HttpConnection
{
    protected override HttpMessageHandler CreateHttpClientHandler(RequestData requestData)
    {
        // The host is defined by the user, therefore use the handler with SSRF protection.
        return handlerFactory.CreateHandler("ElasticSearchAction");
    }
}
