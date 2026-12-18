// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Collections;

namespace Squidex.Domain.Apps.Core.Model;

public class CustomPartitioningTests
{
    private readonly LanguagesConfig languages =
        LanguagesConfig.English
            .Set(Language.DE)
            .Set(Language.IT, true, Language.DE);

    [Fact]
    public void Should_use_wildcard_as_only_key()
    {
        var sut = CreatePartitioning();

        Assert.Equal(["*"], sut.AllKeys.ToArray());
        Assert.Equal("*", sut.Master);
        Assert.Equal("regional", sut.ToString());
    }

    [Fact]
    public void Should_only_require_wildcard()
    {
        var sut = CreatePartitioning();

        Assert.False(sut.IsOptional("*"));
        Assert.True(sut.IsOptional("language=de"));
        Assert.True(sut.IsOptional("language=de;market=ch"));
    }

    [Fact]
    public void Should_take_values_of_language_dimension_from_languages()
    {
        var sut = CreatePartitioning();

        var dimension = sut.Dimensions.Single(x => x.IsLanguage);

        Assert.Equal(["en", "de", "it"], dimension.Values.Select(x => x.Key).ToArray());
        Assert.Equal(["de"], dimension.Values.Single(x => x.Key == "it").Fallback.ToArray());
        Assert.True(dimension.Values.Single(x => x.Key == "en").IsMaster);
    }

    [Theory]
    [InlineData("*")]
    [InlineData("language=en")]
    [InlineData("market=ch")]
    [InlineData("language=de;market=ch")]
    [InlineData("language=de;market=ch;product=pro")]
    [InlineData("market=ch;product=pro")]
    public void Should_contain_valid_keys(string key)
    {
        var sut = CreatePartitioning();

        Assert.True(sut.Contains(key));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de;market=ch")]
    [InlineData("language=fr")]
    [InlineData("language=de;market=us")]
    [InlineData("language=de;color=red")]
    [InlineData("language=de;product=pro;market=ch")]
    [InlineData("language=de;Market=ch")]
    public void Should_not_contain_invalid_keys(string key)
    {
        var sut = CreatePartitioning();

        Assert.False(sut.Contains(key));
    }

    [Fact]
    public void Should_order_candidates_by_dimension_priority()
    {
        var sut = CreatePartitioning();

        var actual = GetCandidates(sut, Requested(("language", "de"), ("market", "ch"), ("product", "pro")));

        string[] expected =
        [
            "language=de;market=ch;product=pro",
            "language=de;market=ch",
            "language=de;product=pro",
            "language=de",
            "language=en;market=ch;product=pro",
            "language=en;market=ch",
            "language=en;product=pro",
            "language=en",
            "market=ch;product=pro",
            "market=ch",
            "product=pro",
            "*",
        ];

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_order_candidates_by_dimension_priority_if_language_is_not_first()
    {
        var sut = CreatePartitioning("market", "language");

        var actual = GetCandidates(sut, Requested(("language", "en"), ("market", "ch")));

        string[] expected =
        [
            "language=en;market=ch",
            "market=ch",
            "language=en",
            "*",
        ];

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_add_fallbacks_of_language_to_candidates()
    {
        var sut = CreatePartitioning("language");

        var actual = GetCandidates(sut, Requested(("language", "it")));

        Assert.Equal(["language=it", "language=de", "language=en", "*"], actual);
    }

    [Fact]
    public void Should_add_fallbacks_of_dimension_value_to_candidates()
    {
        var sut = CreatePartitioning("market");

        var actual = GetCandidates(sut, Requested(("market", "at")));

        Assert.Equal(["market=at", "market=de", "*"], actual);
    }

    [Fact]
    public void Should_ignore_unknown_dimension_values_in_coordinate()
    {
        var sut = CreatePartitioning("language", "market");

        var actual = GetCandidates(sut, Requested(("market", "us"), ("color", "red")));

        Assert.Equal(["*"], actual);
    }

    [Fact]
    public void Should_ignore_casing_of_requested_dimensions()
    {
        var sut = CreatePartitioning("market");

        var actual = GetCandidates(sut, Requested(("Market", "ch")));

        Assert.Equal(["market=ch", "*"], actual);
    }

    [Fact]
    public void Should_return_wildcard_if_nothing_is_requested()
    {
        var sut = CreatePartitioning();

        var actual = GetCandidates(sut, PartitionKey.Wildcard);

        Assert.Equal(["*"], actual);
    }

    [Fact]
    public void Should_not_find_key_if_no_candidate_exists()
    {
        var sut = CreatePartitioning();

        var actual = sut.FindKey(Requested(("market", "ch")), CreateData(["market=de", "language=de;market=ch", "en"]));

        Assert.Null(actual);
    }

    [Fact]
    public void Should_find_key_with_many_dimensions()
    {
        var values = Enumerable.Range(0, 10).Select(x => $"v{x}").ToList();

        var dimensions =
            Enumerable.Range(0, 20)
                .Select(x => new AppPartitionDimension($"d{x}", Values: values.Select(v => new AppPartitionValue(v, Fallback: values.ToReadonlyList())).ToReadonlyList()))
                .ToReadonlyList();

        var sut = new CustomPartitioning("large", new AppPartition(null, dimensions), languages);

        var requested = Requested(Enumerable.Range(0, 20).Select(x => ($"d{x}", "v0")).ToArray());

        Assert.Equal("d0=v5;d1=v2", sut.FindKey(requested, CreateData(["*", "d19=v0", "d0=v5;d1=v3", "d0=v5;d1=v2"])));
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

    private static string[] GetCandidates(CustomPartitioning sut, PartitionKey requested)
    {
        IEnumerable<KeyValuePair<string, string>[]> combinations = [[]];

        foreach (var dimension in sut.Dimensions)
        {
            var values = dimension.Values.Select(x => x.Key).Append(PartitionKey.WildcardText).ToList();

            combinations = combinations.SelectMany(x => values.Select(v => (KeyValuePair<string, string>[])[.. x, KeyValuePair.Create(dimension.Key, v)])).ToList();
        }

        var keys = combinations.Select(x => PartitionKey.Create(x).ToString()).ToList();
        var result = new List<string>();

        // Remove the best key every time to get all keys in the order of the priority.
        while (sut.FindKey(requested, CreateData(keys)) is string key)
        {
            result.Add(key);
            keys.Remove(key);
        }

        return result.ToArray();
    }

    private static ContentFieldData CreateData(IEnumerable<string> keys)
    {
        var result = new ContentFieldData();

        foreach (var key in keys)
        {
            result.AddLocalized(key, "value");
        }

        return result;
    }

    private static PartitionKey Requested(params (string Key, string Value)[] values)
    {
        return PartitionKey.Create(values.Select(x => KeyValuePair.Create(x.Key, x.Value)).ToArray());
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
