// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Entities.Jobs;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Backups.Models;

[Obsolete("Use Jobs endpoint.")]
public sealed class BackupJobsDto : Resource
{
    /// <summary>
    /// The backups.
    /// </summary>
    public BackupJobDto[] Items { get; set; }

    public static BackupJobsDto FromDomain(IEnumerable<Job> jobs, Resources resources)
    {
        var result = new BackupJobsDto
        {
            Items = jobs.Select(x => BackupJobDto.FromDomain(x, resources)).ToArray(),
        };

        return result.CreateLinks(resources);
    }

    private BackupJobsDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        AddSelfLink(ApiUrls.Backups.GetBackups(app));

        if (resources.CanCreateBackup)
        {
            AddPostLink("create",
                ApiUrls.Backups.PostBackup(app));
        }

        return this;
    }
}
