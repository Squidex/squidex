// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Options;
using Squidex.Infrastructure.Validation;

namespace Squidex.Domain.Apps.Entities.Apps.Templates;

public class TemplateDownloaderTests
{
    private const string Commit = "340c220461d7c3b330014d0efe9e33a0b4828613";
    private readonly TemplateDownloader sut = new TemplateDownloader(Options.Create(new TemplatesOptions
    {
        GitHubOrganizations = ["squidex"],
    }));

    [Theory]
    [InlineData("https://github.com/other/templates.git?folder=template&commit=" + Commit)]
    [InlineData("https://github.com.other.com/Squidex/templates.git?folder=template&commit=" + Commit)]
    [InlineData("https://other.com/Squidex/templates.git?folder=template&commit=" + Commit)]
    [InlineData("http://github.com/Squidex/templates.git?folder=template&commit=" + Commit)]
    [InlineData("https://github.com/Squidex/../other/templates.git?folder=template&commit=" + Commit)]
    [InlineData("https://github.com/Squidex/templates.git?folder=..&commit=" + Commit)]
    [InlineData("https://github.com/Squidex/templates.git?folder=template&commit=main")]
    [InlineData("https://github.com/Squidex/templates.git?folder=template")]
    [InlineData("file:///C:/templates")]
    public async Task Should_throw_exception_if_link_is_not_allowed(string link)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => sut.DownloadAsync(link));

        // Errors from git have an inner exception.
        Assert.Null(ex.InnerException);
    }

    [Fact]
    public async Task Should_download_folder_and_delete_it_afterwards()
    {
        string folder;
        await using (var template = await sut.DownloadAsync($"https://github.com/Squidex/templates.git?folder=sample-profile&commit={Commit}"))
        {
            folder = template.Folder;

            Assert.True(File.Exists(Path.Combine(folder, "app.json")));
        }

        Assert.False(Directory.Exists(Path.GetDirectoryName(folder)));
    }

    [Fact]
    public async Task Should_throw_exception_if_commit_does_not_exist()
    {
        var link = "https://github.com/Squidex/templates.git?folder=sample-profile&commit=0000000000000000000000000000000000000000";

        await Assert.ThrowsAsync<ValidationException>(() => sut.DownloadAsync(link));
    }
}
