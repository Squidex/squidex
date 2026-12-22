// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace Squidex.Infrastructure;

public sealed class BsonEscapedDictionarySerializer<TValue, TInstance> : ClassSerializerBase<TInstance> where TInstance : Dictionary<string, TValue?>, new()
{
    private static readonly BsonEscapedDictionarySerializer<TValue, TInstance> Instance = new BsonEscapedDictionarySerializer<TValue, TInstance>();
    private IBsonSerializer<TValue?>? valueSerializer;

    public static void Register()
    {
        BsonSerializer.TryRegisterSerializer(Instance);
    }

    private BsonEscapedDictionarySerializer()
    {
    }

    private IBsonSerializer<TValue?> ValueSerializer()
    {
        // The value serializer is not registered yet, when this serializer is registered.
        return valueSerializer ??= BsonSerializer.LookupSerializer<TValue?>();
    }

    protected override TInstance DeserializeValue(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var reader = context.Reader;
        var serializer = ValueSerializer();

        var result = new TInstance();

        reader.ReadStartDocument();

        while (reader.ReadBsonType() != BsonType.EndOfDocument)
        {
            var key = reader.ReadName(BsonNameDecoder.Instance).BsonToJsonName();

            result.Add(key, serializer.Deserialize(context));
        }

        reader.ReadEndDocument();

        return result;
    }

    protected override void SerializeValue(BsonSerializationContext context, BsonSerializationArgs args, TInstance value)
    {
        var writer = context.Writer;
        var serializer = ValueSerializer();

        writer.WriteStartDocument();

        foreach (var property in value)
        {
            writer.WriteName(property.Key.JsonToBsonName());

            serializer.Serialize(context, property.Value);
        }

        writer.WriteEndDocument();
    }
}
