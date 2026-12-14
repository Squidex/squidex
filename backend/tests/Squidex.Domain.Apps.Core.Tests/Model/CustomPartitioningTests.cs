// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Collections;

namespace Squidex.Domain.Apps.Core.Model;

public class CustomPartitioningTests
{
    private readonly LanguagesConfig languages =
        LanguagesConfig.English
            .Set(Language.DE)
            .Set(Language.IT, true);

    [Fact]
    public void Should_use_languages_as_keys()
    {
        var sut = CreatePartitioning();

        Assert.Equal(["en", "de", "it"], sut.AllKeys.ToArray());
        Assert.Equal("en", sut.Master);
        Assert.Equal("regional", sut.ToString());
    }

    [Theory]
    [InlineData("en")]
    [InlineData("*")]
    [InlineData("market=ch")]
    [InlineData("de;market=ch")]
    [InlineData("de;market=ch;product=pro")]
    [InlineData("market=ch;product=pro")]
    public void Should_contain_valid_keys(string key)
    {
        var sut = CreatePartitioning();

        Assert.True(sut.Contains(key));
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("de;market=us")]
    [InlineData("de;color=red")]
    [InlineData("de;product=pro;market=ch")]
    [InlineData("de;Market=ch")]
    [InlineData("de;language=de")]
    public void Should_not_contain_invalid_keys(string key)
    {
        var sut = CreatePartitioning();

        Assert.False(sut.Contains(key));
    }

    [Fact]
    public void Should_only_require_non_optional_languages()
    {
        var sut = CreatePartitioning();

        Assert.False(sut.IsOptional("de"));
        Assert.True(sut.IsOptional("it"));
        Assert.True(sut.IsOptional("de;market=ch"));
    }

    [Fact]
    public void Should_order_candidates_by_dimension_priority()
    {
        var sut = CreatePartitioning();

        var actual = sut.GetCandidates("de", new Dictionary<string, string>
        {
            ["market"] = "ch",
            ["product"] = "pro",
        });

        string[] expected =
        [
            "de;market=ch;product=pro",
            "de;market=ch",
            "de;product=pro",
            "de",
            "market=ch;product=pro",
            "market=ch",
            "product=pro",
            "*",
        ];

        Assert.Equal(expected, actual.ToArray());
    }

    [Fact]
    public void Should_order_candidates_by_dimension_priority_if_language_is_not_first()
    {
        var sut = CreatePartitioning("market", "language");

        var actual = sut.GetCandidates("de", new Dictionary<string, string>
        {
            ["market"] = "ch",
        });

        string[] expected =
        [
            "de;market=ch",
            "market=ch",
            "de",
            "*",
        ];

        Assert.Equal(expected, actual.ToArray());
    }

    [Fact]
    public void Should_ignore_unknown_dimension_values_in_coordinate()
    {
        var sut = CreatePartitioning();

        var actual = sut.GetCandidates("de", new Dictionary<string, string>
        {
            ["market"] = "us",
            ["color"] = "red",
        });

        Assert.Equal(["de", "*"], actual.ToArray());
    }

    [Fact]
    public void Should_add_fallbacks_of_dimension_value_to_candidates()
    {
        var sut = CreatePartitioning("language", "market");

        var actual = sut.GetCandidates("de", new Dictionary<string, string>
        {
            ["market"] = "at",
        });

        string[] expected =
        [
            "de;market=at",
            "de;market=de",
            "de",
            "market=at",
            "market=de",
            "*",
        ];

        Assert.Equal(expected, actual.ToArray());
    }

    [Fact]
    public void Should_use_wildcard_as_key_if_partition_has_no_language()
    {
        var sut = CreatePartitioning("market");

        Assert.False(sut.HasLanguage);
        Assert.Equal(["*"], sut.AllKeys.ToArray());
        Assert.Equal("*", sut.Master);
        Assert.False(sut.IsOptional("*"));
        Assert.True(sut.IsOptional("market=ch"));
    }

    [Theory]
    [InlineData("*")]
    [InlineData("market=ch")]
    public void Should_contain_valid_keys_if_partition_has_no_language(string key)
    {
        var sut = CreatePartitioning("market");

        Assert.True(sut.Contains(key));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de;market=ch")]
    public void Should_not_contain_language_keys_if_partition_has_no_language(string key)
    {
        var sut = CreatePartitioning("market");

        Assert.False(sut.Contains(key));
    }

    [Fact]
    public void Should_create_candidates_if_partition_has_no_language()
    {
        var sut = CreatePartitioning("market");

        var actual = sut.GetCandidates(null, new Dictionary<string, string>
        {
            ["market"] = "ch",
        });

        Assert.Equal(["market=ch", "*"], actual.ToArray());
    }

    [Fact]
    public void Should_add_master_value_after_fallbacks()
    {
        var dimension = new AppPartitionDimension("market", Values: ReadonlyList.Create(
            new AppPartitionValue("ch", IsMaster: true),
            new AppPartitionValue("de"),
            new AppPartitionValue("at", Fallback: ReadonlyList.Create("ch", "de"))));

        Assert.Equal(["at", "de", "ch"], dimension.GetPriorities("at").ToArray());
        Assert.Equal(["de", "ch"], dimension.GetPriorities("de").ToArray());
        Assert.Equal(["ch"], dimension.GetPriorities("ch").ToArray());
    }

    private CustomPartitioning CreatePartitioning(params string[] order)
    {
        var dimensions = new List<AppPartitionDimension>
        {
            new AppPartitionDimension("language", IsLanguage: true),
            new AppPartitionDimension("market", Values: ReadonlyList.Create(new AppPartitionValue("ch"), new AppPartitionValue("de"), new AppPartitionValue("at", Fallback: ReadonlyList.Create("de")))),
            new AppPartitionDimension("product", Values: ReadonlyList.Create(new AppPartitionValue("basic"), new AppPartitionValue("pro"))),
        };

        if (order.Length > 0)
        {
            dimensions = order.Select(x => dimensions.Single(d => d.Key == x)).ToList();
        }

        return new CustomPartitioning("regional", new AppPartition(null, dimensions.ToReadonlyList()), languages);
    }
}
