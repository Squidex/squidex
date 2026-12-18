// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using NodaTime;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Json.Objects;
using Squidex.Infrastructure.Reflection;
using Squidex.Infrastructure.Security;
using Squidex.Infrastructure.Validation;
using Squidex.Shared;
using Squidex.Shared.Identity;
using Squidex.Web;

#pragma warning disable RECS0033 // Convert 'if' to '||' expression

namespace Squidex.Areas.Api.Controllers.Apps.Models;

public sealed class AppDto : Resource
{
    /// <summary>
    /// The ID of the app.
    /// </summary>
    public DomainId Id { get; set; }

    /// <summary>
    /// The name of the app.
    /// </summary>
    [LocalizedRegularExpression("^[a-z0-9]+(\\-[a-z0-9]+)*$")]
    public string Name { get; set; }

    /// <summary>
    /// The optional label of the app.
    /// </summary>
    public string? Label { get; set; }

    /// <summary>
    /// The optional description of the app.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// The version of the app.
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    /// The timestamp when the app has been created.
    /// </summary>
    public Instant Created { get; set; }

    /// <summary>
    /// The timestamp when the app has been modified last.
    /// </summary>
    public Instant LastModified { get; set; }

    /// <summary>
    /// The ID of the team.
    /// </summary>
    public DomainId? TeamId { get; set; }

    /// <summary>
    /// The permission level of the user.
    /// </summary>
    public IEnumerable<string> Permissions { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Indicates if the user can access the api.
    /// </summary>
    [Obsolete("Use 'roleProperties' field now.")]
    public bool CanAccessApi { get; set; }

    /// <summary>
    /// Indicates if the user can access at least one content.
    /// </summary>
    public bool CanAccessContent { get; set; }

    /// <summary>
    /// The role name of the user.
    /// </summary>
    public string? RoleName { get; set; }

    /// <summary>
    /// The properties from the role.
    /// </summary>
    public JsonObject RoleProperties { get; set; }

    public static AppDto FromDomain(App app, string userId, bool isFrontend, Resources resources)
    {
        var result = SimpleMapper.Map(app, new AppDto());

        var permissions = PermissionSet.Empty;

        var isContributor = false;
        if (app.TryGetContributorRole(userId, isFrontend, out var role))
        {
            isContributor = true;

            result.RoleName = role.Name;
            result.RoleProperties = role.Properties;
            result.Permissions = permissions.ToIds();

            permissions = role.Permissions;
        }
        else if (app.TryGetClientRole(userId, isFrontend, out role))
        {
            result.RoleName = role.Name;
            result.RoleProperties = role.Properties;
            result.Permissions = permissions.ToIds();

            permissions = role.Permissions;
        }
        else
        {
            result.RoleProperties = JsonValue.Object();
        }

        foreach (var (key, value) in resources.Context.UserPrincipal.Claims.GetUIProperties(app.Name))
        {
            result.RoleProperties[key] = value;
        }

        if (resources.Includes(PermissionIds.ForApp(PermissionIds.AppContents, app.Name), permissions))
        {
            result.CanAccessContent = true;
        }

        return result.CreateLinks(app, resources, permissions, isContributor);
    }

    private AppDto CreateLinks(App app, Resources resources, PermissionSet permissions, bool isContributor)
    {
        AddGetLink("ping",
            ApiUrls.Ping.GetAppPing(Name));

        if (app.Image != null)
        {
            AddGetLink("image",
                ApiUrls.AppImage.GetImage(Name));
        }

        if (isContributor)
        {
            AddDeleteLink("leave",
                ApiUrls.AppContributors.DeleteMyself(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppDelete, Name, additional: permissions))
        {
            AddDeleteLink("delete",
                ApiUrls.Apps.DeleteApp(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppTransfer, Name, additional: permissions))
        {
            AddPutLink("transfer",
                ApiUrls.Apps.PutAppTeam(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppUpdate, Name, additional: permissions))
        {
            AddPutLink("update",
                ApiUrls.Apps.PutApp(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppAssetsRead, Name, additional: permissions))
        {
            AddGetLink("assets",
                ApiUrls.Assets.GetAssets(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppJobsRead, Name, additional: permissions))
        {
            AddGetLink("jobs",
                ApiUrls.Jobs.GetJobs(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppScriptLogsRead, Name, additional: permissions))
        {
            AddGetLink("script-logs",
                ApiUrls.ScriptLogs.GetScriptLogs(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppClientsRead, Name, additional: permissions))
        {
            AddGetLink("clients",
                ApiUrls.AppClients.GetClients(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppContributorsRead, Name, additional: permissions))
        {
            AddGetLink("contributors",
                ApiUrls.AppContributors.GetContributors(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppLanguagesRead, Name, additional: permissions))
        {
            AddGetLink("languages",
                ApiUrls.AppLanguages.GetLanguages(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppPartitionsRead, Name, additional: permissions))
        {
            AddGetLink("partitions",
                ApiUrls.AppPartitions.GetPartitions(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppPlansRead, Name, additional: permissions))
        {
            AddGetLink("plans",
                ApiUrls.AppPlans.GetPlans(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppRolesRead, Name, additional: permissions))
        {
            AddGetLink("roles",
                ApiUrls.AppRoles.GetRoles(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppRulesRead, Name, additional: permissions))
        {
            AddGetLink("rules",
                ApiUrls.Rules.GetRules(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppSchemasRead, Name, additional: permissions))
        {
            AddGetLink("schemas",
                ApiUrls.Schemas.GetSchemas(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppWorkflowsRead, Name, additional: permissions))
        {
            AddGetLink("workflows",
                ApiUrls.AppWorkflows.GetWorkflows(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppSchemasCreate, Name, additional: permissions))
        {
            AddPostLink("schemas/create",
                ApiUrls.Schemas.PostSchema(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppAssetsCreate, Name, additional: permissions))
        {
            AddPostLink("assets/create",
                ApiUrls.Schemas.PostSchema(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppImageUpload, Name, additional: permissions))
        {
            AddPostLink("image/upload",
                ApiUrls.Apps.UploadImage(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppImageDelete, Name, additional: permissions))
        {
            AddDeleteLink("image/delete",
                ApiUrls.Apps.DeleteImage(Name));
        }

        if (resources.IsAllowed(PermissionIds.AppAssetsScriptsUpdate, Name, additional: permissions))
        {
            AddDeleteLink("assets/scripts",
                ApiUrls.AppAssets.GetAssetScripts(Name));
        }

        AddGetLink("settings",
            ApiUrls.AppSettings.GetSettings(Name));

        if (resources.IsAllowed(PermissionIds.AppUpdateSettings, Name, additional: permissions))
        {
            AddPutLink("settings/update",
                ApiUrls.AppSettings.PutSettings(Name));
        }

        return this;
    }
}
