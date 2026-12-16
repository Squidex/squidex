// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Squidex.Domain.Apps.Entities.TestHelpers;
using Squidex.Infrastructure.Commands;

namespace Squidex.Web;

public class ResourcesTests : GivenContext
{
    [Fact]
    public void Should_provide_names_from_http_context()
    {
        var httpContext = new DefaultHttpContext();

        httpContext.Features.Set(ApiContext);
        httpContext.Features.Set(Schema);

        var sut = new Resources(new TestController(httpContext));

        Assert.Equal(App.Name, sut.App);
        Assert.Equal(Schema.Name, sut.Schema);
    }

    private sealed class TestController : ApiController
    {
        public TestController(HttpContext httpContext)
            : base(A.Fake<ICommandBus>())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext };
        }
    }
}
