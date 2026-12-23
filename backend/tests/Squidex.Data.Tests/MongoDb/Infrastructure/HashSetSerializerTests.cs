// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using MongoDB.Bson.Serialization;
using Squidex.Infrastructure;
using Squidex.MongoDb.TestHelpers;

namespace Squidex.MongoDb.Infrastructure;

public class HashSetSerializerTests
{
    [Fact]
    public void Should_serialize_and_deserialize_domain_ids()
    {
        var value = new HashSet<DomainId> { DomainId.NewGuid(), DomainId.NewGuid() };

        var serialized = value.SerializeAndDeserializeBson();

        Assert.Equal(value, serialized);
    }

    [Fact]
    public void Should_serialize_and_deserialize_empty_set()
    {
        var value = new HashSet<DomainId>();

        var serialized = value.SerializeAndDeserializeBson();

        Assert.Empty(serialized);
    }

    [Fact]
    public void Should_serialize_and_deserialize_null()
    {
        HashSet<DomainId>? value = null;

        var serialized = value.SerializeAndDeserializeBson();

        Assert.Null(serialized);
    }

    [Fact]
    public void Should_provide_item_serializer_for_filters()
    {
        new HashSet<DomainId>().SerializeAndDeserializeBson();

        var serializer = BsonSerializer.LookupSerializer<HashSet<DomainId>>();

        var hasInfo = ((IBsonArraySerializer)serializer).TryGetItemSerializationInfo(out var info);

        Assert.True(hasInfo);
        Assert.Equal(typeof(DomainId), info.NominalType);
        Assert.Same(BsonSerializer.LookupSerializer<DomainId>(), info.Serializer);
    }
}
