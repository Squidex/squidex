// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Options;
using Squidex.AI.Implementation.OpenAI;
using Squidex.Domain.Apps.Core.Assets;
using Squidex.Domain.Apps.Entities.Assets;
using Squidex.Domain.Apps.Entities.Contents;
using Squidex.Hosting.Web;
using Squidex.Infrastructure;
using GenericUrlGenerator = Squidex.Hosting.Web.UrlGenerator;
using UrlGenerator = Squidex.Pipeline.UrlGenerator;

namespace Squidex.Web.Pipeline;

public class UrlGeneratorTests
{
    public static readonly TheoryData<string, string> BasePaths = new TheoryData<string, string>
    {
        { string.Empty, "https://squidex.io" },
        { "/path", "https://squidex.io/path" },
    };

    private readonly NamedId<DomainId> appId = NamedId.Of(DomainId.NewGuid(), "my-app");

    [Theory]
    [MemberData(nameof(BasePaths))]
    public void Should_build_asset_content_url(string basePath, string baseUrl)
    {
        var sut = CreateSut(basePath);

        Assert.Equal($"{baseUrl}/api/assets/my-app/42/", sut.AssetContent(appId, "42"));
        Assert.Equal($"{baseUrl}/api/assets/my-app/42/", sut.AssetContent(appId, DomainId.Create("42")));
        Assert.Equal($"{baseUrl}/api/assets/my-app/42?version=3", sut.AssetContent(appId, "42", 3));
    }

    [Theory]
    [MemberData(nameof(BasePaths))]
    public void Should_build_asset_thumbnail_url(string basePath, string baseUrl)
    {
        var sut = CreateSut(basePath);

        Assert.Equal($"{baseUrl}/api/assets/my-app/42?width=100&mode=Max", sut.AssetThumbnail(appId, "42", AssetType.Image));
        Assert.Null(sut.AssetThumbnail(appId, "42", AssetType.Video));
    }

    [Theory]
    [MemberData(nameof(BasePaths))]
    public void Should_build_assets_ui_url(string basePath, string baseUrl)
    {
        var sut = CreateSut(basePath);

        Assert.Equal($"{baseUrl}/app/my-app/assets", sut.AssetsUI(appId));
        Assert.Equal($"{baseUrl}/app/my-app/assets?ref=42", sut.AssetsUI(appId, "42"));
    }

    [Theory]
    [MemberData(nameof(BasePaths))]
    public void Should_build_ai_image_url(string basePath, string baseUrl)
    {
        IHttpImageEndpoint sut = CreateSut(basePath);

        Assert.Equal($"{baseUrl}/ai-images/folder/image.webp", sut.GetUrl("folder/image.webp"));
    }

    [Fact]
    public void Should_encode_slug()
    {
        var sut = CreateSut(string.Empty);

        Assert.Equal("https://squidex.io/api/assets/my-app/my%20image%3F?version=3", sut.AssetContent(appId, "my image?", 3));
    }

    private static UrlGenerator CreateSut(string basePath)
    {
        var urlOptions = Options.Create(new UrlOptions { BaseUrl = "https://squidex.io", BasePath = basePath });

        return new UrlGenerator(
            new GenericUrlGenerator(urlOptions),
            A.Fake<IAssetFileStore>(),
            Options.Create(new AssetOptions()),
            Options.Create(new ContentsOptions()));
    }
}
