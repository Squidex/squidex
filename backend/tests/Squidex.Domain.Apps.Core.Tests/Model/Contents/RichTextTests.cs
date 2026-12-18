// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.TestHelpers;
using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Domain.Apps.Core.Model.Contents;

public class RichTextTests
{
    private readonly RichTextNode node = new RichTextNode();

    public RichTextTests()
    {
        var json = TestUtils.DefaultSerializer.Deserialize<JsonValue>(File.ReadAllText("Model/Contents/ComplexText.json"));

        node.TryUse(json, false, SquidexRichText.Options);
    }

    [Fact]
    public void Should_format_to_html()
    {
        var expected = File.ReadAllText("Model/Contents/ComplexText.html");

        Assert.Equal(Sanitize(expected), Sanitize(node.ToHtml()));
    }

    [Fact]
    public void Should_format_to_minimized_html()
    {
        var expected = File.ReadAllText("Model/Contents/ComplexText.min.html");

        Assert.Equal(Sanitize(expected), Sanitize(node.ToHtml(0)));
    }

    [Fact]
    public void Should_format_to_markdown()
    {
        var expected = File.ReadAllText("Model/Contents/ComplexText.md");

        Assert.Equal(Sanitize(expected), Sanitize(node.ToMarkdown()));
    }

    [Fact]
    public void Should_format_to_text()
    {
        var expected = File.ReadAllText("Model/Contents/ComplexText.txt");

        Assert.Equal(Sanitize(expected), Sanitize(node.ToText()));
    }

    [Fact]
    public void Should_encode_text_in_html_only()
    {
        var text = CreateParagraph("<img src=x onerror=alert(1)> & more");

        Assert.Equal("<p>&lt;img src=x onerror=alert(1)&gt; &amp; more</p>", Sanitize(text.ToHtml(0)));
        Assert.Equal("<img src=x onerror=alert(1)> & more", Sanitize(text.ToText()));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData(" JavaScript:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("data:text/html,x")]
    public void Should_not_write_script_links(string href)
    {
        var html = CreateParagraph("link", href).ToHtml(0);

        Assert.DoesNotContain("href", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://squidex.io")]
    [InlineData("/relative")]
    [InlineData("mailto:hello@squidex.io")]
    public void Should_write_normal_links(string href)
    {
        var html = CreateParagraph("link", href).ToHtml(0);

        Assert.Contains($"href=\"{href}\"", html, StringComparison.Ordinal);
    }

    private static RichTextNode CreateParagraph(string text, string? href = null)
    {
        var textNode = JsonValue.Object().Add("type", "text").Add("text", text);

        if (href != null)
        {
            var link = JsonValue.Object().Add("type", "link").Add("attrs", JsonValue.Object().Add("href", href));

            textNode.Add("marks", JsonValue.Array(link));
        }

        var paragraph = JsonValue.Object().Add("type", "paragraph").Add("content", JsonValue.Array(textNode));

        return RichTextNode.Create(paragraph, SquidexRichText.Options);
    }

    private static string Sanitize(string source)
    {
        return source.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
    }
}
