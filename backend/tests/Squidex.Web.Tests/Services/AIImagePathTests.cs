// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Web.Services;

public class AIImagePathTests
{
    private const string DefaultPattern = "dall-e/{IMAGE_ID}";
    private static readonly string ImageId = Guid.NewGuid().ToString();

    [Fact]
    public void Should_accept_generated_image_with_default_pattern()
    {
        Assert.True(AIImagePath.IsGeneratedImage($"dall-e/{ImageId}", DefaultPattern));
    }

    [Fact]
    public void Should_accept_generated_image_with_custom_pattern()
    {
        Assert.True(AIImagePath.IsGeneratedImage($"ai/{ImageId}/{ImageId}.webp", "ai/{IMAGE_ID}/{IMAGE_ID}.webp"));
    }

    [Fact]
    public void Should_accept_fixed_path_if_pattern_has_no_placeholder()
    {
        Assert.True(AIImagePath.IsGeneratedImage("ai/image.webp", "ai/image.webp"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("dall-e/")]
    [InlineData("dall-e/not-a-guid")]
    [InlineData("diagnostics/gcdump/2026-01-01-00-00-00.gcdump")]
    [InlineData("3f9c2bde-1a7e-4a51-9c39-1f0a5d5b6e01_0")]
    [InlineData("3f9c2bde-1a7e-4a51-9c39-1f0a5d5b6e01_3f9c2bde-1a7e-4a51-9c39-1f0a5d5b6e01_0")]
    [InlineData("dall-e/3f9c2bde-1a7e-4a51-9c39-1f0a5d5b6e01/../backup_0")]
    [InlineData("dall-e/3f9c2bde-1a7e-4a51-9c39-1f0a5d5b6e01_0")]
    public void Should_reject_other_files(string? path)
    {
        Assert.False(AIImagePath.IsGeneratedImage(path, DefaultPattern));
    }

    [Fact]
    public void Should_reject_different_ids_for_multiple_placeholders()
    {
        var path = $"ai/{ImageId}/{Guid.NewGuid()}";

        Assert.False(AIImagePath.IsGeneratedImage(path, "ai/{IMAGE_ID}/{IMAGE_ID}"));
    }

    [Fact]
    public void Should_reject_if_pattern_is_empty()
    {
        Assert.False(AIImagePath.IsGeneratedImage($"dall-e/{ImageId}", null));
    }
}
