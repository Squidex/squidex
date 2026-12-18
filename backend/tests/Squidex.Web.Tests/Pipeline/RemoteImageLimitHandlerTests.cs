// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Net;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Squidex.Domain.Apps.Entities.Assets;
using Squidex.Pipeline;

namespace Squidex.Web.Pipeline;

public class RemoteImageLimitHandlerTests
{
    private readonly AssetOptions options = new AssetOptions { MaxSize = 10_000, MaxResizeDimension = 100 };

    [Fact]
    public async Task Should_return_image_within_limits()
    {
        var image = CreateImage(100, 100);

        var response = await SendAsync(image);

        Assert.Equal(image, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Should_throw_exception_if_image_has_too_many_pixels()
    {
        await Assert.ThrowsAsync<HttpRequestException>(() => SendAsync(CreateImage(101, 10)));
    }

    [Fact]
    public async Task Should_throw_exception_if_content_is_too_large()
    {
        await Assert.ThrowsAsync<HttpRequestException>(() => SendAsync(new byte[10_001]));
    }

    private async Task<HttpResponseMessage> SendAsync(byte[] content)
    {
        var sut = new RemoteImageLimitHandler(Options.Create(options))
        {
            InnerHandler = new StaticHandler(content),
        };

        using var httpClient = new HttpClient(sut);

        return await httpClient.GetAsync("https://squidex.io/image.png", HttpCompletionOption.ResponseHeadersRead);
    }

    private static byte[] CreateImage(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height);
        using var stream = new MemoryStream();

        image.SaveAsPng(stream);

        return stream.ToArray();
    }

    private sealed class StaticHandler(byte[] content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new MemoryStream(content)),
            });
        }
    }
}
