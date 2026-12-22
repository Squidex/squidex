// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Contents;
using Squidex.Infrastructure.Json.Objects;
using Squidex.MongoDb.TestHelpers;

namespace Squidex.MongoDb.Infrastructure;

public class EscapedDictionarySerializerTests
{
    [Fact]
    public void Should_serialize_and_deserialize_content_data()
    {
        var value =
            new ContentData()
                .AddField("title",
                    new ContentFieldData()
                        .AddLocalized("en", "Title")
                        .AddLocalized("de", "Titel"))
                .AddField("references",
                    new ContentFieldData()
                        .AddInvariant(JsonValue.Array("id1", "id2")))
                .AddField("json",
                    new ContentFieldData()
                        .AddInvariant(JsonValue.Object().Add("$type", "type").Add("with.dot", 1)));

        var serialized = value.SerializeAndDeserializeBson();

        Assert.Equal(value, serialized);
    }

    [Fact]
    public void Should_serialize_and_deserialize_content_data_with_null_field()
    {
        var value =
            new ContentData()
                .AddField("empty", null)
                .AddField("title",
                    new ContentFieldData()
                        .AddInvariant("Title"));

        var serialized = value.SerializeAndDeserializeBson();

        Assert.Equal(value, serialized);
    }

    [Fact]
    public void Should_serialize_and_deserialize_content_data_with_many_fields()
    {
        var value = new ContentData();

        for (var i = 0; i < 100; i++)
        {
            value.AddField($"field{i}",
                new ContentFieldData()
                    .AddInvariant(i));
        }

        var serialized = value.SerializeAndDeserializeBson();

        Assert.Equal(value, serialized);
    }

    [Fact]
    public void Should_serialize_and_deserialize_empty_content_data()
    {
        var value = new ContentData();

        var serialized = value.SerializeAndDeserializeBson();

        Assert.Empty(serialized);
    }

    [Fact]
    public void Should_return_same_name_instance_for_repeated_names()
    {
        var value =
            new ContentData()
                .AddField("title",
                    new ContentFieldData()
                        .AddInvariant("Title"));

        var serialized1 = value.SerializeAndDeserializeBson();
        var serialized2 = value.SerializeAndDeserializeBson();

        Assert.Same(serialized1.Keys.Single(), serialized2.Keys.Single());
    }
}
