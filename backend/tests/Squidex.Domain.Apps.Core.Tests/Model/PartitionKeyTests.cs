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
    public void Should_format_dimensions_sorted_by_name()
    {
        var sut = PartitionKey.Create(
        [
            KeyValuePair.Create("product", "pro"),
            KeyValuePair.Create("market", "ch"),
            KeyValuePair.Create("language", "de"),
        ]);

        Assert.Equal("language=de;market=ch;product=pro", sut.ToString());
        Assert.False(sut.IsWildcard);
    }

    [Fact]
    public void Should_omit_dimensions_without_value()
    {
        var sut = PartitionKey.Create(
        [
            KeyValuePair.Create("market", string.Empty),
            KeyValuePair.Create("product", "pro"),
        ]);

        Assert.Equal("product=pro", sut.ToString());
    }

    [Fact]
    public void Should_omit_dimensions_with_wildcard_value()
    {
        var sut = PartitionKey.Create([
            KeyValuePair.Create("language", "*"),
            KeyValuePair.Create("market", "ch"),
        ]);

        Assert.Equal("market=ch", sut.ToString());
    }

    [Theory]
    [InlineData("", "ch")]
    [InlineData("mar;ket", "ch")]
    [InlineData("mar=ket", "ch")]
    [InlineData("market", "ch;language=de")]
    public void Should_throw_exception_if_dimension_is_not_valid(string name, string value)
    {
        Assert.Throws<ArgumentException>(() => PartitionKey.Create([KeyValuePair.Create(name, value)]));
    }

    [Fact]
    public void Should_be_wildcard_if_nothing_is_set()
    {
        var sut = PartitionKey.Create([]);

        Assert.Equal("*", sut.ToString());
        Assert.True(sut.IsWildcard);
        Assert.Equal(PartitionKey.Wildcard, sut);
    }

    [Fact]
    public void Should_be_wildcard_by_default()
    {
        var sut = default(PartitionKey);

        Assert.Equal("*", sut.ToString());
        Assert.True(sut.IsWildcard);
        Assert.Empty(GetDimensions(sut));
    }

    [Fact]
    public void Should_create_from_values()
    {
        var sut = PartitionKey.CreateFromValues(["market=ch", " language = de "]);

        Assert.Equal("language=de;market=ch", sut.ToString());
    }

    [Theory]
    [InlineData("language=de;market=ch")]
    [InlineData("market=ch;language=de")]
    [InlineData(" market = ch ; language = de ;")]
    public void Should_create_from_full_key(string value)
    {
        var sut = PartitionKey.CreateFromValues([value, "product=pro"]);

        Assert.Equal("language=de;market=ch;product=pro", sut.ToString());
    }

    [Fact]
    public void Should_use_last_value_of_dimension_when_creating_from_values()
    {
        var sut = PartitionKey.CreateFromValues(["market=ch", "Market=de"]);

        Assert.Equal("market=de", sut.ToString());
    }

    [Fact]
    public void Should_ignore_invalid_values_when_creating_from_values()
    {
        var sut = PartitionKey.CreateFromValues(["*", "de", "=ch", " =de", "market=ch; =de"]);

        Assert.Equal("market=ch", sut.ToString());
    }

    [Fact]
    public void Should_create_wildcard_from_wildcard_value()
    {
        var sut = PartitionKey.CreateFromValues(["*"]);

        Assert.True(sut.IsWildcard);
    }

    [Fact]
    public void Should_parse_key_with_dimensions()
    {
        var isValid = PartitionKey.TryParse("language=de;market=ch;product=pro", out var sut);

        Assert.True(isValid);
        Assert.Equal("language=de;market=ch;product=pro", sut.ToString());
        Assert.Equal([("language", "de"), ("market", "ch"), ("product", "pro")], GetDimensions(sut));
    }

    [Fact]
    public void Should_reuse_string_if_parsed_key_is_canonical()
    {
        var key = "language=de;market=ch";

        _ = PartitionKey.TryParse(key, out var sut);

        Assert.Same(key, sut.ToString());
    }

    [Fact]
    public void Should_be_equal_if_parsed_and_created()
    {
        _ = PartitionKey.TryParse("market=ch;language=de", out var parsed);

        var created = PartitionKey.Create([KeyValuePair.Create("language", "de"), KeyValuePair.Create("market", "ch")]);

        Assert.Equal(created, parsed);
        Assert.Equal(created.GetHashCode(), parsed.GetHashCode());
    }

    [Fact]
    public void Should_sort_dimensions_when_parsing()
    {
        var isValid = PartitionKey.TryParse("market=ch;language=de", out var sut);

        Assert.True(isValid);
        Assert.Equal("language=de;market=ch", sut.ToString());
    }

    [Fact]
    public void Should_parse_wildcard()
    {
        var isValid = PartitionKey.TryParse("*", out var sut);

        Assert.True(isValid);
        Assert.True(sut.IsWildcard);
    }

    [Theory]
    [InlineData("")]
    [InlineData("de")]
    [InlineData("iv")]
    [InlineData("de;market=ch")]
    [InlineData("language=de;;market=ch")]
    [InlineData("market=")]
    [InlineData("=ch")]
    [InlineData("market=ch;market=de")]
    [InlineData("market=ch;Market=de")]
    [InlineData("market=ch;language=de;market=de")]
    [InlineData("market=ch;")]
    [InlineData(";market=ch")]
    [InlineData("language=*")]
    [InlineData("language=*;market=ch")]
    public void Should_not_parse_invalid_key(string key)
    {
        var isValid = PartitionKey.TryParse(key, out _);

        Assert.False(isValid);
    }

    [Fact]
    public void Should_be_equal_if_dimensions_are_equal()
    {
        var lhs = PartitionKey.Create([KeyValuePair.Create("market", "ch"), KeyValuePair.Create("language", "de")]);
        var rhs = PartitionKey.Create([KeyValuePair.Create("language", "de"), KeyValuePair.Create("market", "ch")]);

        Assert.Equal(lhs, rhs);
        Assert.True(lhs == rhs);
        Assert.Equal(lhs.GetHashCode(), rhs.GetHashCode());
    }

    [Fact]
    public void Should_not_be_equal_if_dimensions_are_different()
    {
        var lhs = PartitionKey.Create([KeyValuePair.Create("market", "ch")]);
        var rhs = PartitionKey.Create([KeyValuePair.Create("market", "de")]);

        Assert.NotEqual(lhs, rhs);
        Assert.True(lhs != rhs);
    }

    private static List<(string Name, string Value)> GetDimensions(PartitionKey key)
    {
        var result = new List<(string Name, string Value)>();

        foreach (var (name, value) in key)
        {
            result.Add((name.ToString(), value.ToString()));
        }

        return result;
    }
}
