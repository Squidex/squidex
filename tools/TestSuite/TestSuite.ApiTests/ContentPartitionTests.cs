// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Newtonsoft.Json.Linq;
using Squidex.ClientLibrary;
using TestSuite.Fixtures;

#pragma warning disable SA1300 // Element should begin with upper-case letter
#pragma warning disable SA1507 // Code should not contain multiple blank lines in a row

namespace TestSuite.ApiTests;

public sealed class ContentPartitionTests(ClientFixture fixture) : IClassFixture<ClientFixture>
{
    private const string FieldName = "text";
    private const string PartitionKey = "regional";

    public ClientFixture _ { get; } = fixture;

    [Fact]
    public async Task Should_return_all_partitions_without_header()
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create content.
        var content = await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
                ["market=ch"] = "Swiss",
            }),
            ContentCreateOptions.AsPublish);


        // STEP 2: Get content.
        var content_2 = await contents.GetAsync(content.Id);

        Assert.Equal("Default", (string?)content_2.Data[FieldName]["*"]);
        Assert.Equal("Swiss", (string?)content_2.Data[FieldName]["market=ch"]);
    }

    [Theory]
    [InlineData("ch", "Swiss")]
    [InlineData("de", "German")]
    [InlineData("at", "German")]
    public async Task Should_resolve_partition(string market, string expected)
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create content.
        var content = await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
                ["market=ch"] = "Swiss",
                ["market=de"] = "German",
            }),
            ContentCreateOptions.AsPublish);


        // STEP 2: Get content with the market.
        var content_2 = await contents.GetAsync(content.Id, QueryContext.Default.WithPartition("market", market));

        // Without a language dimension the resolved value is invariant.
        Assert.Equal(expected, (string?)content_2.Data[FieldName]["iv"]);
    }

    [Theory]
    [InlineData("*", "ch", "Swiss")]
    [InlineData("*", "*", "Default")]
    public async Task Should_ignore_wildcard_values(string language, string market, string expected)
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create content.
        var content = await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
                ["market=ch"] = "Swiss",
            }),
            ContentCreateOptions.AsPublish);


        // STEP 2: Get content with wildcard values.
        var partitions = new Dictionary<string, string>
        {
            ["language"] = language,
            ["market"] = market,
        };

        var content_2 = await contents.GetAsync(content.Id, QueryContext.Default.WithPartitions(partitions));

        Assert.Equal(expected, (string?)content_2.Data[FieldName]["iv"]);
    }

    [Fact]
    public async Task Should_resolve_wildcard_if_partition_has_no_value()
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create content.
        var content = await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
            }),
            ContentCreateOptions.AsPublish);


        // STEP 2: Get content with the market.
        var content_2 = await contents.GetAsync(content.Id, QueryContext.Default.WithPartition("market", "ch"));

        Assert.Equal("Default", (string?)content_2.Data[FieldName]["iv"]);
    }

    [Theory]
    [InlineData("de", "ch", "Grüezi")]
    [InlineData("de", "at", "Hallo")]
    [InlineData("en", "ch", "Hello")]
    public async Task Should_resolve_partition_with_language(string language, string market, string expected)
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: true);


        // STEP 1: Create content.
        var content = await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
                ["language=en"] = "Hello",
                ["language=de"] = "Hallo",
                ["language=de;market=ch"] = "Grüezi",
            }),
            ContentCreateOptions.AsPublish);


        // STEP 2: Get content with the language and market.
        var content_2 = await contents.GetAsync(content.Id, QueryContext.Default.WithPartition("language", language).WithPartition("market", market));

        // The language is a normal dimension, therefore the resolved value is invariant.
        Assert.Equal(expected, (string?)content_2.Data[FieldName]["iv"]);
    }

    [Fact]
    public async Task Should_use_fallback_of_language()
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: true);


        // STEP 1: Create content.
        var content = await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
                ["language=en"] = "Hello",
            }),
            ContentCreateOptions.AsPublish);


        // STEP 2: Get content with a language without value.
        var content_2 = await contents.GetAsync(content.Id, QueryContext.Default.WithPartition("language", "de"));

        // The master language is the fallback of all other languages.
        Assert.Equal("Hello", (string?)content_2.Data[FieldName]["iv"]);
    }

    [Fact]
    public async Task Should_save_null_partition()
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create content.
        var content = await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
                ["market=ch"] = null,
            }),
            ContentCreateOptions.AsPublish);


        // STEP 2: Get content.
        var content_2 = await contents.GetAsync(content.Id);

        Assert.Equal(JTokenType.Null, content_2.Data[FieldName]["market=ch"]?.Type);
    }

    [Theory]
    [InlineData("market=xx")]
    [InlineData("country=ch")]
    [InlineData("de")]
    [InlineData("language=de")]
    [InlineData("market=*")]
    public async Task Should_not_create_content_with_invalid_partition(string key)
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create content.
        var ex = await Assert.ThrowsAnyAsync<SquidexException>(() =>
        {
            return contents.CreateAsync(
                CreateData(new JObject
                {
                    ["*"] = "Default",
                    [key] = "Invalid",
                }),
                ContentCreateOptions.AsPublish);
        });

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Should_create_and_query_content_with_graphql()
    {
        // STEP 0: Create app and schema.
        var (app, contents) = await CreateAppAsync(withLanguage: false);


        // STEP 1: Create content.
        var mutation = new
        {
            query = $"mutation {{ createMySchemaContent(data: {{ {FieldName}: {{ iv: \"Default\" }} }}, publish: true) {{ id }} }}",
        };

        var created = await app.SharedDynamicContents.GraphQlAsync<JObject>(mutation);

        var content = await contents.GetAsync((string)created["createMySchemaContent"]!["id"]!);

        Assert.Equal("Default", (string?)content.Data[FieldName]["*"]);


        // STEP 2: Query content.
        var query = new
        {
            query = $"{{ queryMySchemaContents {{ data {{ {FieldName} {{ iv }} }} }} }}",
        };

        var result = await app.SharedDynamicContents.GraphQlAsync<JObject>(query);

        Assert.Equal("Default", (string?)result["queryMySchemaContents"]![0]!["data"]![FieldName]!["iv"]);


        // STEP 3: Query content with resolved partitions.
        var resolved = await app.SharedDynamicContents.GraphQlAsync<JObject>(query, QueryContext.Default.WithPartition("market", "ch"));

        Assert.Equal("Default", (string?)resolved["queryMySchemaContents"]![0]!["data"]![FieldName]!["iv"]);
    }

    [Fact]
    public async Task Should_update_partition_values_with_graphql()
    {
        // STEP 0: Create app and schema.
        var (app, contents) = await CreateAppAsync(withLanguage: false);


        // STEP 1: Create content.
        var mutation = new
        {
            query = $"mutation Create($values: JsonScalar) {{ createMySchemaContent(data: {{ {FieldName}: {{ partitions: $values }} }}, publish: true) {{ id data {{ {FieldName} {{ iv partitions }} }} }} }}",
            variables = new
            {
                values = new Dictionary<string, string> { ["*"] = "Default", ["market=ch"] = "Swiss" },
            },
        };

        var created = await app.SharedDynamicContents.GraphQlAsync<JObject>(mutation);
        var createdField = created["createMySchemaContent"]!["data"]![FieldName]!;

        Assert.Equal("Default", (string?)createdField["iv"]);
        Assert.Equal("Swiss", (string?)createdField["partitions"]!["market=ch"]);


        // STEP 2: Get content.
        var content = await contents.GetAsync((string)created["createMySchemaContent"]!["id"]!);

        Assert.Equal("Default", (string?)content.Data[FieldName]["*"]);
        Assert.Equal("Swiss", (string?)content.Data[FieldName]["market=ch"]);
    }

    [Fact]
    public async Task Should_not_delete_partition_if_used_by_schema()
    {
        // STEP 0: Create app and schema.
        var (app, _) = await CreateAppAsync(withLanguage: false);


        // STEP 1: Delete partition.
        var ex = await Assert.ThrowsAnyAsync<SquidexException>(() =>
        {
            return app.Apps.DeletePartitionAsync(PartitionKey);
        });

        Assert.Equal(400, ex.StatusCode);
    }

    [Theory]
    [InlineData("*", "Default")]
    [InlineData("market=ch", "Swiss")]
    public async Task Should_query_by_partition_with_json(string key, string value)
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create contents.
        var content = await CreateContentsAsync(contents);


        // STEP 2: Query by the value of the partition.
        var query = new ContentQuery
        {
            JsonQuery = new
            {
                filter = new { path = $"data.{FieldName}.{key}", op = "eq", value },
                sort = new[] { new { path = $"data.{FieldName}.{key}" } },
            },
        };

        var found = await contents.GetAsync(query);

        Assert.Equal(content.Id, Assert.Single(found.Items).Id);
    }

    [Fact]
    public async Task Should_query_by_wildcard_with_odata()
    {
        // STEP 0: Create app and schema.
        var contents = await CreateSchemaAsync(withLanguage: false);


        // STEP 1: Create contents.
        var content = await CreateContentsAsync(contents);


        // STEP 2: Query by the wildcard, which is called 'iv' in OData.
        var found = await contents.GetAsync(new ContentQuery
        {
            Filter = $"data/{FieldName}/iv eq 'Default'",
            OrderBy = $"data/{FieldName}/iv asc",
        });

        Assert.Equal(content.Id, Assert.Single(found.Items).Id);
    }

    [Fact]
    public async Task Should_not_add_field_with_unknown_partition()
    {
        // STEP 0: Create app and schema.
        var (app, _) = await CreateAppAsync(withLanguage: false);


        // STEP 1: Add field.
        var ex = await Assert.ThrowsAnyAsync<SquidexException>(() =>
        {
            return app.Schemas.PostFieldAsync("my-schema", new AddFieldDto
            {
                Name = "other",
                Partitioning = "unknown",
                Properties = new StringFieldPropertiesDto(),
            });
        });

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Should_not_update_partition_with_null_dimension()
    {
        // STEP 0: Create app and schema.
        var (app, _) = await CreateAppAsync(withLanguage: false);


        // STEP 1: Update partition.
        var ex = await Assert.ThrowsAnyAsync<SquidexException>(() =>
        {
            return app.Apps.PutPartitionAsync(PartitionKey, new UpdateAppPartitionDto { Dimensions = [null!] });
        });

        Assert.Equal(400, ex.StatusCode);
    }

    private async Task<IContentsClient<DynamicContent, DynamicData>> CreateSchemaAsync(bool withLanguage)
    {
        var (_, contents) = await CreateAppAsync(withLanguage);

        return contents;
    }

    private async Task<(ISquidexClient, IContentsClient<DynamicContent, DynamicData>)> CreateAppAsync(bool withLanguage)
    {
        var (app, _) = await _.PostAppAsync();

        await app.Apps.PostLanguageAsync(new AddLanguageDto { Language = "de" });
        await app.Apps.PostPartitionAsync(new AddAppPartitionDto { Key = PartitionKey });

        var dimensions = new List<AppPartitionDimensionDto>();

        if (withLanguage)
        {
            dimensions.Add(new AppPartitionDimensionDto
            {
                Key = "language",
                IsLanguage = true,
            });
        }

        dimensions.Add(new AppPartitionDimensionDto
        {
            Key = "market",
            Values =
            [
                new AppPartitionValueDto
                {
                    Key = "ch",
                },
                new AppPartitionValueDto
                {
                    Key = "de",
                },
                new AppPartitionValueDto
                {
                    Key = "at",
                    Fallback = ["de"],
                },
            ],
        });

        await app.Apps.PutPartitionAsync(PartitionKey, new UpdateAppPartitionDto { Dimensions = dimensions });

        var schemaName = "my-schema";
        var schemaRequest = new CreateSchemaDto
        {
            Name = schemaName,
            Fields =
            [
                new UpsertSchemaFieldDto
                {
                    Name = FieldName,
                    Partitioning = PartitionKey,
                    Properties = new StringFieldPropertiesDto(),
                },
            ],
            IsPublished = true,
        };

        await app.Schemas.PostSchemaAsync(schemaRequest);

        return (app, app.DynamicContents(schemaName));
    }

    private static async Task<DynamicContent> CreateContentsAsync(IContentsClient<DynamicContent, DynamicData> contents)
    {
        await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Other",
                ["market=ch"] = "Other Swiss",
            }),
            ContentCreateOptions.AsPublish);

        return await contents.CreateAsync(
            CreateData(new JObject
            {
                ["*"] = "Default",
                ["market=ch"] = "Swiss",
            }),
            ContentCreateOptions.AsPublish);
    }

    private static DynamicData CreateData(JObject value)
    {
        return new DynamicData
        {
            [FieldName] = value,
        };
    }
}
