// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace Squidex.Infrastructure;

public sealed class BsonHashSetSerializer<T> : ClassSerializerBase<HashSet<T>>, IBsonArraySerializer
{
    private static readonly BsonHashSetSerializer<T> Instance = new BsonHashSetSerializer<T>();
    private IBsonSerializer<T>? itemSerializer;

    public static void Register()
    {
        BsonSerializer.TryRegisterSerializer(Instance);
    }

    private BsonHashSetSerializer()
    {
    }

    private IBsonSerializer<T> ItemSerializer()
    {
        // The item serializer is not registered yet, when this serializer is registered.
        return itemSerializer ??= BsonSerializer.LookupSerializer<T>();
    }

    public bool TryGetItemSerializationInfo(out BsonSerializationInfo serializationInfo)
    {
        // Needed for filters on the items, for example to query by reference.
        serializationInfo = new BsonSerializationInfo(null, ItemSerializer(), typeof(T));
        return true;
    }

    protected override HashSet<T> DeserializeValue(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var reader = context.Reader;
        var serializer = ItemSerializer();

        // The default serializer creates the set with reflection for each document.
        var result = new HashSet<T>();

        reader.ReadStartArray();

        while (reader.ReadBsonType() != BsonType.EndOfDocument)
        {
            result.Add(serializer.Deserialize(context));
        }

        reader.ReadEndArray();

        return result;
    }

    protected override void SerializeValue(BsonSerializationContext context, BsonSerializationArgs args, HashSet<T> value)
    {
        var writer = context.Writer;
        var serializer = ItemSerializer();

        writer.WriteStartArray();

        foreach (var item in value)
        {
            serializer.Serialize(context, item);
        }

        writer.WriteEndArray();
    }
}
