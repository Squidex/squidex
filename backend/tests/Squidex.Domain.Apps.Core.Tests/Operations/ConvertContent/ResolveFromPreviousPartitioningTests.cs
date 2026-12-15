// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.ConvertContent;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Domain.Apps.Core.Operations.ConvertContent;

public class ResolveFromPreviousPartitioningTests
{
    private static readonly AppPartitionDimension Language = new AppPartitionDimension("language", IsLanguage: true);

    private static readonly AppPartitionDimension Market =
        new AppPartitionDimension("market", Values: ReadonlyList.Create(new AppPartitionValue("ch"), new AppPartitionValue("de")));

    private readonly App app = new App
    {
        Languages = LanguagesConfig.English.Set(Infrastructure.Language.DE),
        Partitions = AppPartitions.Empty
            .Add("regional").Update("regional", null, ReadonlyList.Create(Language, Market))
            .Add("market").Update("market", null, ReadonlyList.Create(Market)),
    };

    [Fact]
    public void Should_resolve_custom_from_invariant()
    {
        var source = new ContentFieldData().AddInvariant("A");

        var actual = Convert("regional", source);

        Assert.Equal(new ContentFieldData().AddLocalized("*", "A"), actual);
    }

    [Fact]
    public void Should_resolve_custom_from_languages()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("en", "EN")
                .AddLocalized("de", "DE");

        var actual = Convert("regional", source);

        var expected =
            new ContentFieldData()
                .AddLocalized("*", "EN")
                .AddLocalized("language=de", "DE");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_resolve_custom_from_master_if_partition_has_no_language()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("de", "DE")
                .AddLocalized("en", "EN");

        var actual = Convert("market", source);

        Assert.Equal(new ContentFieldData().AddLocalized("*", "EN"), actual);
    }

    [Fact]
    public void Should_resolve_custom_from_first_value_if_nothing_else_found()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("de", "DE")
                .AddLocalized("it", "IT");

        var actual = Convert("market", source);

        Assert.Equal(new ContentFieldData().AddLocalized("*", "DE"), actual);
    }

    [Fact]
    public void Should_not_override_custom_values()
    {
        var source =
            new ContentFieldData()
                .AddInvariant("A")
                .AddLocalized("de", "DE")
                .AddLocalized("*", "B")
                .AddLocalized("language=de", "C");

        var actual = Convert("regional", source);

        var expected =
            new ContentFieldData()
                .AddLocalized("*", "B")
                .AddLocalized("language=de", "C");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_return_same_custom_value_if_all_keys_are_valid()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("language=de;market=ch", "A");

        var actual = Convert("regional", source);

        Assert.Same(source, actual);
    }

    [Fact]
    public void Should_return_same_custom_value_if_empty()
    {
        var source = new ContentFieldData();

        var actual = Convert("regional", source);

        Assert.Same(source, actual);
    }

    [Fact]
    public void Should_resolve_invariant_from_wildcard()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("market=ch", "CH")
                .AddLocalized("*", "A");

        var actual = Convert("invariant", source);

        Assert.Equal(new ContentFieldData().AddInvariant("A"), actual);
    }

    [Fact]
    public void Should_resolve_master_language_from_wildcard()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("market=ch", "CH")
                .AddLocalized("*", "A");

        var actual = Convert("language", source);

        Assert.Equal("A", actual?["en"].AsString);
    }

    [Fact]
    public void Should_not_resolve_custom_from_removed_dimension_value()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("market=at", "AT");

        var actual = Convert("market", source);

        Assert.Empty(actual!);
    }

    [Fact]
    public void Should_resolve_languages_from_language_dimension()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("*", "A")
                .AddLocalized("language=de", "DE")
                .AddLocalized("language=it", "IT")
                .AddLocalized("language=de;market=ch", "DE-CH")
                .AddLocalized("market=de", "Market");

        var actual = Convert("language", source);

        var expected =
            new ContentFieldData()
                .AddLocalized("en", "A")
                .AddLocalized("de", "DE");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_prefer_master_language_over_wildcard()
    {
        var source =
            new ContentFieldData()
                .AddLocalized("*", "A")
                .AddLocalized("language=en", "EN");

        var actual = Convert("language", source);

        Assert.Equal(new ContentFieldData().AddLocalized("en", "EN"), actual);
    }

    private ContentFieldData? Convert(string partitioning, ContentFieldData source)
    {
        var field = Fields.String(1, "string", Partitioning.FromString(partitioning));

        return new ResolveFromPreviousPartitioning(app).ConvertFieldAfter(field, source);
    }
}
