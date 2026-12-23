// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Infrastructure;

public sealed class BsonJsonValueSerializer : SerializerBase<JsonValue>
{
    private static readonly BsonJsonValueSerializer Instance = new BsonJsonValueSerializer();
    private IBsonSerializer<JsonObject>? objectSerializer;

    public static void Register()
    {
        BsonSerializer.TryRegisterSerializer(Instance);
    }

    private BsonJsonValueSerializer()
    {
    }

    public override JsonValue Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var reader = context.Reader;

        switch (reader.CurrentBsonType)
        {
            case BsonType.Undefined:
                reader.ReadUndefined();
                return JsonValue.Null;
            case BsonType.Null:
                reader.ReadNull();
                return JsonValue.Null;
            case BsonType.Boolean:
                return reader.ReadBoolean();
            case BsonType.Double:
                return reader.ReadDouble();
            case BsonType.Int32:
                return reader.ReadInt32();
            case BsonType.Int64:
                return reader.ReadInt64();
            case BsonType.String:
                return reader.ReadString();
            case BsonType.Array:
                return DeserializeArray(context, args);
            case BsonType.Document:
                return ObjectSerializer().Deserialize(context);
            default:
                ThrowHelper.NotSupportedException("Unsupported Representation.");
                return default!;
        }
    }

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, JsonValue value)
    {
        var writer = context.Writer;

        switch (value.Value)
        {
            case null:
                writer.WriteNull();
                break;
            case bool b:
                writer.WriteBoolean(b);
                break;
            case string s:
                writer.WriteString(s);
                break;
            case double n:
                writer.WriteDouble(n);
                break;
            case JsonArray a:
                SerializeArray(context, args, a);
                break;
            case JsonObject o:
                ObjectSerializer().Serialize(context, o);
                break;
            default:
                ThrowHelper.NotSupportedException();
                break;
        }
    }

    private JsonArray DeserializeArray(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        var reader = context.Reader;
        var result = new JsonArray();

        reader.ReadStartArray();

        while (reader.ReadBsonType() != BsonType.EndOfDocument)
        {
            result.Add(Deserialize(context, args));
        }

        reader.ReadEndArray();

        return result;
    }

    private void SerializeArray(BsonSerializationContext context, BsonSerializationArgs args, JsonArray value)
    {
        var writer = context.Writer;

        writer.WriteStartArray();

        foreach (var item in value)
        {
            Serialize(context, args, item);
        }

        writer.WriteEndArray();
    }

    private IBsonSerializer<JsonObject> ObjectSerializer()
    {
        // The object serializer is registered before this serializer, but we keep the lookup lazy anyway.
        return objectSerializer ??= BsonSerializer.LookupSerializer<JsonObject>();
    }
}
