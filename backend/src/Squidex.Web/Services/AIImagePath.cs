// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Web.Services;

public static class AIImagePath
{
    private const string Placeholder = "{IMAGE_ID}";
    private static readonly int GuidLength = Guid.Empty.ToString().Length;

    public static bool IsGeneratedImage(string? path, string? pattern)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        var index = pattern.IndexOf(Placeholder, StringComparison.Ordinal);
        if (index < 0)
        {
            return string.Equals(path, pattern, StringComparison.Ordinal);
        }

        if (path.Length < index + GuidLength)
        {
            return false;
        }

        // The AI image tool replaces the placeholder with a new GUID, so only these paths can be generated images.
        var id = path.Substring(index, GuidLength);
        if (!Guid.TryParseExact(id, "D", out _))
        {
            return false;
        }

        return string.Equals(path, pattern.Replace(Placeholder, id, StringComparison.Ordinal), StringComparison.Ordinal);
    }
}
