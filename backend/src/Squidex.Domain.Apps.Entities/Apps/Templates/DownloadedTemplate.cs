// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Domain.Apps.Entities.Apps.Templates;

public sealed class DownloadedTemplate(DirectoryInfo directory, string folder) : IAsyncDisposable
{
    public string Folder { get; } = Path.Combine(directory.FullName, folder);

    public ValueTask DisposeAsync()
    {
        // Git creates readonly files, which cannot be deleted under Windows.
        foreach (var file in directory.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            file.Attributes = FileAttributes.Normal;
        }

        directory.Delete(true);

        return default;
    }
}
