// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using LibGit2Sharp;
using Microsoft.Extensions.Options;
using Squidex.Infrastructure.Translations;
using Squidex.Infrastructure.Validation;

namespace Squidex.Domain.Apps.Entities.Apps.Templates;

public sealed class TemplateDownloader(IOptions<TemplatesOptions> options)
{
    private readonly TemplatesOptions options = options.Value;

    public async Task<DownloadedTemplate> DownloadAsync(string template)
    {
        var link = TemplateLink.Parse(template);

        // Templates can also add contributors and webhooks, therefore only known organizations are allowed.
        if (link == null || !options.GitHubOrganizations.Contains(link.Organization, StringComparer.OrdinalIgnoreCase))
        {
            throw new ValidationException(T.Get("apps.templateLinkNotAllowed"));
        }

        var directory = Directory.CreateTempSubdirectory("template_");

        var downloaded = new DownloadedTemplate(directory, link.Folder);
        try
        {
            Repository.Clone(link.RepositoryUrl, directory.FullName, new CloneOptions { Checkout = false });

            using (var repository = new Repository(directory.FullName))
            {
                LibGit2Sharp.Commands.Checkout(repository, link.Commit);
            }

            if (!Directory.Exists(downloaded.Folder))
            {
                throw new ValidationException(T.Get("apps.templateLinkNotFound"));
            }

            return downloaded;
        }
        catch (Exception ex)
        {
            await downloaded.DisposeAsync();

            if (ex is LibGit2SharpException)
            {
                throw new ValidationException(T.Get("apps.templateLinkNotFound"), ex);
            }

            throw;
        }
    }
}
