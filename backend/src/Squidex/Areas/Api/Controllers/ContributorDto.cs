// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Translations;
using Squidex.Shared.Identity;
using Squidex.Shared.Users;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers;

public sealed class ContributorDto : Resource
{
    /// <summary>
    /// The ID of the user that contributes to the app.
    /// </summary>
    public string ContributorId { get; set; }

    /// <summary>
    /// The display name.
    /// </summary>
    public string ContributorName { get; set; }

    /// <summary>
    /// The email address.
    /// </summary>
    public string ContributorEmail { get; set; }

    /// <summary>
    /// The role of the contributor.
    /// </summary>
    public string? Role { get; set; }

    public static ContributorDto FromDomain(string id, string role)
    {
        var result = new ContributorDto { ContributorId = id, Role = role };

        return result;
    }

    public ContributorDto CreateUser(IDictionary<string, IUser> users)
    {
        if (users.TryGetValue(ContributorId, out var user))
        {
            ContributorName = user.Claims.DisplayName()!;
            ContributorEmail = user.Email;
        }
        else
        {
            ContributorName = T.Get("common.notFoundValue");
        }

        return this;
    }

    public ContributorDto CreateAppLinks(Resources resources)
    {
        if (resources.IsUser(ContributorId))
        {
            return this;
        }

        var app = resources.App;

        if (resources.CanAssignContributor)
        {
            AddPostLink("update",
                ApiUrls.AppContributors.PostContributor(app));
        }

        if (resources.CanRevokeContributor)
        {
            AddDeleteLink("delete",
                ApiUrls.AppContributors.DeleteContributor(app, ContributorId));
        }

        return this;
    }

    public ContributorDto CreateTeamLinks(Resources resources)
    {
        if (resources.IsUser(ContributorId))
        {
            return this;
        }

        var team = resources.Team;

        if (resources.CanAssignTeamContributor)
        {
            AddPostLink("update",
                ApiUrls.TeamContributors.PostContributor(team));
        }

        if (resources.CanRevokeTeamContributor)
        {
            AddDeleteLink("delete",
                ApiUrls.TeamContributors.DeleteContributor(team, ContributorId));
        }

        return this;
    }
}
