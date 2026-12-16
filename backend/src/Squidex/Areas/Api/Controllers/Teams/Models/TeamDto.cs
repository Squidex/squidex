// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using NodaTime;
using Squidex.Domain.Apps.Core.Teams;
using Squidex.Domain.Apps.Entities.Teams;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Reflection;
using Squidex.Infrastructure.Security;
using Squidex.Shared;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Teams.Models;

public sealed class TeamDto : Resource
{
    /// <summary>
    /// The ID of the team.
    /// </summary>
    public DomainId Id { get; set; }

    /// <summary>
    /// The name of the team.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The version of the team.
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    /// The timestamp when the team has been created.
    /// </summary>
    public Instant Created { get; set; }

    /// <summary>
    /// The timestamp when the team has been modified last.
    /// </summary>
    public Instant LastModified { get; set; }

    /// <summary>
    /// The role name of the user.
    /// </summary>
    public string? RoleName { get; set; }

    public static TeamDto FromDomain(Team team, string userId, Resources resources)
    {
        var result = SimpleMapper.Map(team, new TeamDto());

        var permissions = PermissionSet.Empty;

        if (team.TryGetContributorRole(userId, out _))
        {
            permissions = new PermissionSet(PermissionIds.ForApp(PermissionIds.TeamAdmin, team: team.Id.ToString()));
        }

        return result.CreateLinks(team, resources, permissions, true);
    }

    private TeamDto CreateLinks(Team team, Resources resources, PermissionSet permissions, bool isContributor)
    {
        var teamId = Id.ToString();

        if (isContributor)
        {
            AddDeleteLink("leave",
                ApiUrls.TeamContributors.DeleteMyself(teamId));
        }

        if (resources.IsAllowed(PermissionIds.TeamUpdate, team: teamId, additional: permissions))
        {
            AddPutLink("update",
                ApiUrls.Teams.PutTeam(teamId));
        }

        if (resources.IsAllowed(PermissionIds.TeamContributorsRead, team: teamId, additional: permissions))
        {
            AddGetLink("contributors",
                ApiUrls.TeamContributors.GetContributors(teamId));
        }

        if (resources.IsAllowed(PermissionIds.TeamPlansRead, team: teamId, additional: permissions))
        {
            AddGetLink("plans",
                ApiUrls.TeamPlans.GetTeamPlans(teamId));
        }

        if (resources.IsAllowed(PermissionIds.TeamAuthRead, team: teamId, additional: permissions))
        {
            AddGetLink("auth",
                ApiUrls.Teams.GetTeamAuth(teamId));
        }

        if (resources.IsAllowed(PermissionIds.TeamDelete, team: teamId, additional: permissions))
        {
            AddDeleteLink("delete",
                ApiUrls.Teams.DeleteTeam(teamId));
        }

        return this;
    }
}
