// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Domain.Apps.Core.TestHelpers;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.Validation;

namespace Squidex.Domain.Apps.Core.Operations.ValidateContent;

public class CustomPartitionValidationTests : IClassFixture<TranslationsFixture>
{
    private readonly List<ValidationError> errors = [];
    private readonly PartitionResolver partitionResolver;
    private readonly Schema schema;

    public CustomPartitionValidationTests()
    {
        var app = new App
        {
            Languages = LanguagesConfig.English.Set(Language.DE),
            Partitions = AppPartitions.Empty.Add("regional").Update("regional", null, ReadonlyList.Create(
                    new AppPartitionDimension("language", IsLanguage: true),
                    new AppPartitionDimension("market", Values: ReadonlyList.Create(new AppPartitionValue("ch"), new AppPartitionValue("at"))))),
        };

        partitionResolver = app.PartitionResolver();

        schema =
            new Schema { Name = "my-schema" }
                .AddString(1, "myField", new Partitioning("regional"),
                    new StringFieldProperties { IsRequired = true, MaxLength = 5 });
    }

    [Fact]
    public async Task Should_not_add_error_if_all_keys_are_valid()
    {
        var data =
            new ContentData()
                .AddField("myField",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "de")
                        .AddLocalized("de;market=ch", "de-ch")
                        .AddLocalized("market=at", "at"));

        await data.ValidateAsync(partitionResolver, errors, schema);

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Should_add_error_if_key_is_not_valid()
    {
        var data =
            new ContentData()
                .AddField("myField",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de", "de")
                        .AddLocalized("de;market=us", "de-us"));

        await data.ValidateAsync(partitionResolver, errors, schema);

        errors.Should().BeEquivalentTo(
            [
                new ValidationError("Not a known regional.", "myField.de;market=us"),
            ]);
    }

    [Fact]
    public async Task Should_add_error_if_required_language_is_missing()
    {
        var data =
            new ContentData()
                .AddField("myField",
                    new ContentFieldData()
                        .AddLocalized("en", "en")
                        .AddLocalized("de;market=ch", "de-ch"));

        await data.ValidateAsync(partitionResolver, errors, schema);

        errors.Should().BeEquivalentTo(
            [
                new ValidationError("Field is required.", "myField.de"),
            ]);
    }

    [Fact]
    public async Task Should_not_add_error_if_required_languages_are_covered_by_wildcard()
    {
        var data =
            new ContentData()
                .AddField("myField",
                    new ContentFieldData()
                        .AddLocalized("*", "all"));

        await data.ValidateAsync(partitionResolver, errors, schema);

        Assert.Empty(errors);
    }

    [Fact]
    public async Task Should_validate_values_of_custom_partition_keys()
    {
        var data =
            new ContentData()
                .AddField("myField",
                    new ContentFieldData()
                        .AddLocalized("*", "all")
                        .AddLocalized("de;market=ch", "too long"));

        await data.ValidateAsync(partitionResolver, errors, schema);

        errors.Should().BeEquivalentTo(
            [
                new ValidationError("Must not have more than 5 character(s).", "myField.de;market=ch"),
            ]);
    }
}
