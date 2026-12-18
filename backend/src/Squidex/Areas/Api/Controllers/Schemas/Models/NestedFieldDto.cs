// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Validation;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Schemas.Models;

public sealed class NestedFieldDto : Resource
{
    /// <summary>
    /// The ID of the field.
    /// </summary>
    public long FieldId { get; set; }

    /// <summary>
    /// The name of the field. Must be unique within the schema.
    /// </summary>
    [LocalizedRequired]
    [LocalizedRegularExpression("^[a-z0-9]+(\\-[a-z0-9]+)*$")]
    public string Name { get; set; }

    /// <summary>
    /// Defines if the field is hidden.
    /// </summary>
    public bool IsHidden { get; set; }

    /// <summary>
    /// Defines if the field is locked.
    /// </summary>
    public bool IsLocked { get; set; }

    /// <summary>
    /// Defines if the field is disabled.
    /// </summary>
    public bool IsDisabled { get; set; }

    /// <summary>
    /// The field properties.
    /// </summary>
    [LocalizedRequired]
    public FieldPropertiesDto Properties { get; set; }

    public void CreateLinks(Resources resources, string schema, long parentId, bool allowUpdate)
    {
        allowUpdate = allowUpdate && !IsLocked;

        if (allowUpdate)
        {
            var app = resources.App;

            AddPutLink("update",
                ApiUrls.SchemaFields.PutNestedField(app, schema, parentId, FieldId));

            if (IsHidden)
            {
                AddPutLink("show",
                    ApiUrls.SchemaFields.ShowNestedField(app, schema, parentId, FieldId));
            }
            else
            {
                AddPutLink("hide",
                    ApiUrls.SchemaFields.HideNestedField(app, schema, parentId, FieldId));
            }

            if (IsDisabled)
            {
                AddPutLink("enable",
                    ApiUrls.SchemaFields.EnableNestedField(app, schema, parentId, FieldId));
            }
            else
            {
                AddPutLink("disable",
                    ApiUrls.SchemaFields.DisableNestedField(app, schema, parentId, FieldId));
            }

            if (!IsLocked)
            {
                AddPutLink("lock",
                    ApiUrls.SchemaFields.LockNestedField(app, schema, parentId, FieldId));
            }

            AddDeleteLink("delete",
                ApiUrls.SchemaFields.DeleteNestedField(app, schema, parentId, FieldId));
        }
    }
}
