// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Squidex.Web.Pipeline;

public class CachingManagerTests
{
    [Fact]
    public async Task Should_add_headers_in_parallel_when_features_have_been_changed()
    {
        // The error depends on the timing, therefore we need a lot of attempts.
        for (var i = 0; i < 200_000; i++)
        {
            var httpContext = new DefaultHttpContext();
            var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

            var sut = new CachingManager(httpContextAccessor, Options.Create(new CachingOptions()));

            httpContext.Request.Headers["X-Fields"] = "field";
            sut.Start(httpContext);

            // Setting a feature invalidates the cached features of the HTTP context.
            httpContext.Features.Set(new object());

            await Parallel.ForEachAsync(Enumerable.Range(0, 2), (_, _) =>
            {
                sut.AddHeader("X-Fields");
                return default;
            });
        }
    }
}
