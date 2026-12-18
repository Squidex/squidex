// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using Squidex.Domain.Apps.Entities.Assets;

namespace Squidex.Pipeline;

public sealed class RemoteImageLimitHandler(IOptions<AssetOptions> assetOptions) : DelegatingHandler
{
    private readonly AssetOptions assetOptions = assetOptions.Value;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        try
        {
            await CheckAsync(response.Content, cancellationToken);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private async Task CheckAsync(HttpContent content,
        CancellationToken ct)
    {
        var maxSize = assetOptions.MaxSize > 0 ? assetOptions.MaxSize : int.MaxValue;

        // Throws an exception if the content is too large, even if there is no content length.
        await content.LoadIntoBufferAsync(Math.Min(maxSize, int.MaxValue), ct);

        var maxDimension = (long)assetOptions.MaxResizeDimension;

        if (maxDimension <= 0)
        {
            return;
        }

        // Only reads the header, because decoding allocates memory for all pixels of all frames.
        var image = Image.Identify(await content.ReadAsByteArrayAsync(ct));

        var pixels = (long)image.Width * image.Height * Math.Max(1, image.FrameMetadataCollection.Count);

        if (image.Width > maxDimension || image.Height > maxDimension || pixels > maxDimension * maxDimension)
        {
            throw new HttpRequestException("Remote image is too large.");
        }
    }
}
