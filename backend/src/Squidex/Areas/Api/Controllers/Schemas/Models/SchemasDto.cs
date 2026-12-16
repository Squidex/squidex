// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Schemas.Models;

public sealed class SchemasDto : Resource
{
    /// <summary>
    /// The schemas.
    /// </summary>
    public SchemaDto[] Items { get; set; }

    public static SchemasDto FromDomain(IList<Schema> schemas, Resources resources)
    {
        var result = new SchemasDto
        {
            Items = schemas.Select(x => SchemaDto.FromDomain(x, resources)).ToArray(),
        };

        return result.CreateLinks(resources);
    }

    private SchemasDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        AddSelfLink(ApiUrls.Schemas.GetSchemas(app));

        if (resources.CanCreateSchema)
        {
            AddPostLink("create",
                ApiUrls.Schemas.PostSchema(app));
        }

        return this;
    }
}
