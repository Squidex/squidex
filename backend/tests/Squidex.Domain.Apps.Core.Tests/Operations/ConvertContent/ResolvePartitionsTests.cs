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

namespace Squidex.Domain.Apps.Core.Operations.ConvertContent;

public class ResolvePartitionsTests
{
    private readonly PartitionResolver partitionResolver;
    private readonly Schema schema;

    public ResolvePartitionsTests()
    {
        var app = new App
        {
            Languages = LanguagesConfig.English.Set(Language.DE),
            Partitions = AppPartitions.Empty
                .Add("regional")
                .Update("regional", null, ReadonlyList.Create(
                    new AppPartitionDimension("language", IsLanguage: true),
                    new AppPartitionDimension("market", Values: ReadonlyList.Create(new AppPartitionValue("ch"), new AppPartitionValue("at", Fallback: ReadonlyList.Create("ch"))))))
                .Add("markets")
                .Update("markets", null, ReadonlyList.Create(
                    new AppPartitionDimension("market", Values: ReadonlyList.Create(new AppPartitionValue("ch"), new AppPartitionValue("at"))))),
        };

        partitionResolver = app.PartitionResolver();

        schema =
            new Schema { Name = "my-schema" }
                .AddString(1, "regional", new Partitioning("regional"))
                .AddString(2, "localized", Partitioning.Language)
                .AddString(3, "markets", new Partitioning("markets"));
    }

    [Fact]
    public void Should_resolve_most_specific_value_per_language()
    {
        var source =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "de")
                        .AddLocalized("de;market=ch", "de-ch")
                        .AddLocalized("market=at", "at"));

        var actual = Convert(source, "ch");

        var expected =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "de-ch"));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_prefer_language_over_other_dimensions()
    {
        var source =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("de", "de")
                        .AddLocalized("market=at", "at"));

        var actual = Convert(source, "at");

        var expected =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("en", "at")
                        .AddLocalized("de", "de"));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_use_wildcard_value_as_last_candidate()
    {
        var source =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("*", "all")
                        .AddLocalized("en", "en"));

        var actual = Convert(source, null);

        var expected =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "all"));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_use_fallback_of_dimension_value()
    {
        var source =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "de")
                        .AddLocalized("de;market=ch", "de-ch"));

        var actual = Convert(source, "at");

        var expected =
            new ContentData()
                .AddField("regional",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "de-ch"));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_resolve_to_invariant_value_if_partition_has_no_language()
    {
        var source =
            new ContentData()
                .AddField("markets",
                    new ContentFieldData()
                        .AddLocalized("*", "all")
                        .AddLocalized("market=ch", "ch"));

        var actual = Convert(source, "ch");

        var expected =
            new ContentData()
                .AddField("markets",
                    new ContentFieldData()
                        .AddInvariant("ch"));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Should_not_change_other_fields()
    {
        var source =
            new ContentData()
                .AddField("localized",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "de"));

        var actual = Convert(source, "ch");

        Assert.Equal(source, actual);
    }

    private ContentData Convert(ContentData source, string? market)
    {
        var coordinate = new Dictionary<string, string>();

        if (market != null)
        {
            coordinate["market"] = market;
        }

        return new ContentConverter(ResolvedComponents.Empty, schema)
            .Add(new ResolvePartitions(partitionResolver, coordinate))
            .Convert(source);
    }
}
