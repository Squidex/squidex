// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Collections.Concurrent;
using System.Text;
using MongoDB.Bson.IO;

namespace Squidex.Infrastructure;

public sealed class BsonNameDecoder : INameDecoder
{
    private const int MaxLength = 64;
    private const int MaxEntries = 10_000;
    private static readonly ConcurrentDictionary<string, string> Names = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> NamesBySpan = Names.GetAlternateLookup<ReadOnlySpan<char>>();

    public static readonly BsonNameDecoder Instance = new BsonNameDecoder();

    private BsonNameDecoder()
    {
    }

    public string Decode(BsonStream stream, UTF8Encoding encoding)
    {
        var bytes = stream.ReadCStringBytes();

        // Field names repeat in every document, therefore we return the same string instance for short names.
        if (bytes.Count > MaxLength)
        {
            return encoding.GetString(bytes);
        }

        Span<char> buffer = stackalloc char[MaxLength];

        var chars = buffer[..encoding.GetChars(bytes, buffer)];
        if (NamesBySpan.TryGetValue(chars, out var name))
        {
            return name;
        }

        name = new string(chars);

        if (Names.Count < MaxEntries)
        {
            Names.TryAdd(name, name);
        }

        return name;
    }

    public void Inform(string name)
    {
    }
}
