// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Domain.Apps.Core.Model;

public class PartitionKeyTests
{
    [Fact]
    public void Should_format_language_first_and_sort_dimensions_by_name()
    {
        var actual = PartitionKey.Format("de", new Dictionary<string, string>
        {
            ["product"] = "pro",
            ["market"] = "ch",
        });

        Assert.Equal("de;market=ch;product=pro", actual);
    }

    [Fact]
    public void Should_format_wildcard_if_nothing_is_set()
    {
        var actual = PartitionKey.Format(null, []);

        Assert.Equal(PartitionKey.Wildcard, actual);
    }

    [Fact]
    public void Should_format_language_only()
    {
        var actual = PartitionKey.Format("de", []);

        Assert.Equal("de", actual);
    }

    [Fact]
    public void Should_format_dimensions_without_language()
    {
        var actual = PartitionKey.Format(null, new Dictionary<string, string> { ["market"] = "ch" });

        Assert.Equal("market=ch", actual);
    }

    [Fact]
    public void Should_parse_key_with_language_and_dimensions()
    {
        var isValid = PartitionKey.TryParse("de;market=ch;product=pro", out var language, out var dimensions);

        Assert.True(isValid);
        Assert.Equal("de", language);
        Assert.Equal("ch", dimensions["market"]);
        Assert.Equal("pro", dimensions["product"]);
    }

    [Fact]
    public void Should_parse_wildcard()
    {
        var isValid = PartitionKey.TryParse("*", out var language, out var dimensions);

        Assert.True(isValid);
        Assert.Null(language);
        Assert.Empty(dimensions);
    }

    [Theory]
    [InlineData("")]
    [InlineData("market=ch;de")]
    [InlineData("de;;market=ch")]
    [InlineData("de;market=")]
    [InlineData("de;=ch")]
    [InlineData("de;market=ch;market=de")]
    public void Should_not_parse_invalid_key(string key)
    {
        var isValid = PartitionKey.TryParse(key, out _, out _);

        Assert.False(isValid);
    }

    [Theory]
    [InlineData("de", "de")]
    [InlineData("de;market=ch", "de")]
    [InlineData("market=ch", "iv")]
    [InlineData("*", "iv")]
    [InlineData("iv", "iv")]
    public void Should_get_language_from_key(string key, string expected)
    {
        var actual = PartitionKey.GetLanguage(key);

        Assert.Equal(expected, actual);
    }
}
