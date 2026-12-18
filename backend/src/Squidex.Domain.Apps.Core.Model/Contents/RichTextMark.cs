// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Json.Objects;
using Squidex.Text.RichText.Model;

namespace Squidex.Domain.Apps.Core.Contents;

internal sealed class RichTextMark : IMark
{
    private static readonly string[] ScriptSchemes = ["javascript:", "vbscript:", "data:"];
    private JsonObject? attrs;

    public bool IsHtml { get; set; }

    public string Type { get; private set; } = string.Empty;

    public bool TryUse(JsonValue source, RichTextOptions options)
    {
        attrs = null;

        if (source.Value is not JsonObject obj)
        {
            return false;
        }

        var isValid = true;
        foreach (var (key, value) in obj)
        {
            switch (key)
            {
                case "type" when value.Value is string type && options.IsSupportedMarkType(type):
                    Type = type;
                    break;
                case "attrs" when value.Value is JsonObject attrs:
                    this.attrs = attrs;
                    break;
            }
        }

        isValid &= !string.IsNullOrWhiteSpace(Type);
        return isValid;
    }

    public int GetIntAttr(string name, int defaultValue = 0)
    {
        return attrs.GetIntAttr(name, defaultValue);
    }

    public string GetStringAttr(string name, string defaultValue = "")
    {
        var value = attrs.GetStringAttr(name, defaultValue);

        if (IsHtml && name == "href" && IsScript(value))
        {
            return defaultValue;
        }

        return value;
    }

    private static bool IsScript(string url)
    {
        // Browsers ignore control characters and white spaces in the scheme.
        var normalized = string.Concat(url.Where(x => !char.IsControl(x) && !char.IsWhiteSpace(x)));

        return ScriptSchemes.Any(x => normalized.StartsWith(x, StringComparison.OrdinalIgnoreCase));
    }
}
