// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Domain.Apps.Entities.Schemas.Commands;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.Reflection;
using Squidex.Infrastructure.Validation;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Schemas.Models;

[OpenApiRequest]
public sealed class UpdateSchemaDto
{
    /// <summary>
    /// Optional label for the editor.
    /// </summary>
    [LocalizedStringLength(100)]
    public string? Label { get; set; }

    /// <summary>
    /// Hints to describe the schema.
    /// </summary>
    [LocalizedStringLength(1000)]
    public string? Hints { get; set; }

    /// <summary>
    /// The url to a the sidebar plugin for content lists.
    /// </summary>
    public string? ContentsSidebarUrl { get; set; }

    /// <summary>
    /// The url to a the sidebar plugin for content items.
    /// </summary>
    public string? ContentSidebarUrl { get; set; }

    /// <summary>
    /// The url to the editor plugin.
    /// </summary>
    public string? ContentEditorUrl { get; set; }

    /// <summary>
    /// The url to the content list plugin.
    /// </summary>
    public string? ContentsListUrl { get; set; }

    /// <summary>
    /// True to validate the content items on publish.
    /// </summary>
    public bool ValidateOnPublish { get; set; }

    /// <summary>
    /// The fields for automation processes.
    /// </summary>
    public FieldNames? SearchFields { get; init; }

    /// <summary>
    /// Tags for automation processes.
    /// </summary>
    public ReadonlyList<string>? Tags { get; set; }

    public UpdateSchema ToCommand()
    {
        var properties = SimpleMapper.Map(this, new SchemaProperties());

        return new UpdateSchema { Properties = properties };
    }
}
