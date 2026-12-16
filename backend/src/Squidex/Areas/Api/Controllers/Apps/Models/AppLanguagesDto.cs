// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Apps;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps.Models;

public sealed class AppLanguagesDto : Resource
{
    /// <summary>
    /// The languages.
    /// </summary>
    public AppLanguageDto[] Items { get; set; }

    public static AppLanguagesDto FromDomain(App app, Resources resources)
    {
        var config = app.Languages;

        var result = new AppLanguagesDto
        {
            Items = config.Values
                .Select(x => AppLanguageDto.FromDomain(x.Key, x.Value, config))
                .Select(x => x.CreateLinks(resources, app))
                .OrderByDescending(x => x.IsMaster).ThenBy(x => x.Iso2Code)
                .ToArray(),
        };

        return result.CreateLinks(resources);
    }

    private AppLanguagesDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        AddSelfLink(ApiUrls.AppLanguages.GetLanguages(app));

        if (resources.CanCreateLanguage)
        {
            AddPostLink("create",
                ApiUrls.AppLanguages.PostLanguage(app));
        }

        return this;
    }
}
