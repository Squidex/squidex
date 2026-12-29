// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Text.RegularExpressions;

namespace Squidex.Domain.Apps.Entities.Apps.Templates;

public sealed partial record TemplateLink(string Organization, string RepositoryUrl, string Folder, string Commit)
{
    public static bool IsLink(string? template)
    {
        return template?.Contains("://", StringComparison.Ordinal) == true;
    }

    public static TemplateLink? Parse(string template)
    {
        var match = LinkRegex.Match(template);
        if (!match.Success)
        {
            return null;
        }

        return new TemplateLink(
            match.Groups["Organization"].Value,
            match.Groups["Url"].Value,
            match.Groups["Folder"].Value,
            match.Groups["Commit"].Value);
    }

    // The format is strict, because the link comes from the user and the folder is used in a local path.
    [GeneratedRegex(@"\A(?<Url>https://github\.com/(?<Organization>[A-Za-z0-9-]+)/[A-Za-z0-9._-]+\.git)\?folder=(?<Folder>[A-Za-z0-9_-]+)&commit=(?<Commit>[0-9a-f]{40})\z", RegexOptions.ExplicitCapture)]
    private static partial Regex LinkRegex { get; }
}
