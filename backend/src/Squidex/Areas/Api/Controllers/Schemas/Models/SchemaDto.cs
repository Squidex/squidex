// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using NodaTime;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.Reflection;
using Squidex.Infrastructure.Validation;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Schemas.Models;

public class SchemaDto : Resource
{
    /// <summary>
    /// The ID of the schema.
    /// </summary>
    public DomainId Id { get; set; }

    /// <summary>
    /// The user that has created the schema.
    /// </summary>
    [LocalizedRequired]
    public RefToken CreatedBy { get; set; }

    /// <summary>
    /// The user that has updated the schema.
    /// </summary>
    [LocalizedRequired]
    public RefToken LastModifiedBy { get; set; }

    /// <summary>
    /// The name of the schema. Unique within the app.
    /// </summary>
    [LocalizedRequired]
    [LocalizedRegularExpression("^[a-z0-9]+(\\-[a-z0-9]+)*$")]
    public string Name { get; set; }

    /// <summary>
    /// The type of the schema.
    /// </summary>
    public SchemaType Type { get; set; }

    /// <summary>
    /// The name of the category.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// The schema properties.
    /// </summary>
    [LocalizedRequired]
    public SchemaPropertiesDto Properties { get; set; } = new SchemaPropertiesDto();

    /// <summary>
    /// Indicates if the schema is a singleton.
    /// </summary>
    [Obsolete("Use 'type' field now.")]
    public bool IsSingleton
    {
        get => Type == SchemaType.Singleton;
    }

    /// <summary>
    /// Indicates if the schema is published.
    /// </summary>
    public bool IsPublished { get; set; }

    /// <summary>
    /// The date and time when the schema has been created.
    /// </summary>
    public Instant Created { get; set; }

    /// <summary>
    /// The date and time when the schema has been modified last.
    /// </summary>
    public Instant LastModified { get; set; }

    /// <summary>
    /// The version of the schema.
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    /// The scripts.
    /// </summary>
    [LocalizedRequired]
    public SchemaScriptsDto Scripts { get; set; } = new SchemaScriptsDto();

    /// <summary>
    /// The preview Urls.
    /// </summary>
    [LocalizedRequired]
    public ReadonlyDictionary<string, string> PreviewUrls { get; set; }

    /// <summary>
    /// The name of fields that are used in content lists.
    /// </summary>
    [LocalizedRequired]
    public FieldNames FieldsInLists { get; set; }

    /// <summary>
    /// The name of fields that are used in content references.
    /// </summary>
    [LocalizedRequired]
    public FieldNames FieldsInReferences { get; set; }

    /// <summary>
    /// The field rules.
    /// </summary>
    public List<FieldRuleDto> FieldRules { get; set; } = [];

    /// <summary>
    /// The list of fields.
    /// </summary>
    [LocalizedRequired]
    public List<FieldDto> Fields { get; set; } = [];

    public static SchemaDto FromDomain(Schema schema, Resources resources)
    {
        var result = new SchemaDto();

        SimpleMapper.Map(schema, result);
        SimpleMapper.Map(schema.Scripts, result.Scripts);
        SimpleMapper.Map(schema.Properties, result.Properties);

        foreach (var rule in schema.FieldRules)
        {
            result.FieldRules.Add(FieldRuleDto.FromDomain(rule));
        }

        foreach (var field in schema.Fields)
        {
            result.Fields.Add(FieldDto.FromDomain(field));
        }

        result.CreateLinks(resources);

        return result;
    }

    protected virtual void CreateLinks(Resources resources)
    {
        var app = resources.App;

        var allowUpdate = resources.CanUpdateSchema(Name);

        AddSelfLink(ApiUrls.Schemas.GetSchema(app, Name));

        if (resources.CanReadContent(Name) && Type != SchemaType.Component)
        {
            AddGetLink("contents",
                ApiUrls.Contents.GetContents(app, Name));
        }

        if (resources.CanManageIndexes(Name) && Type == SchemaType.Default)
        {
            AddGetLink("indexes",
                ApiUrls.SchemaIndexes.GetIndexes(app, Name));
        }

        if (resources.CanCreateContent(Name) && Type == SchemaType.Default)
        {
            AddPostLink("contents/create",
                ApiUrls.Contents.PostContent(app, Name));

            AddPostLink("contents/create/publish",
                ApiUrls.Contents.PostContent(app, Name) + "?publish=true");
        }

        if (resources.CanMigrateSchemaContents(Name) && Type != SchemaType.Component)
        {
            AddPostLink("contents/migrate",
                ApiUrls.SchemaContents.PostContentMigration(app, Name));
        }

        if (resources.CanExportContents(Name) && Type != SchemaType.Component)
        {
            AddPostLink("contents/export",
                ApiUrls.SchemaContents.PostContentExport(app, Name));
        }

        if (resources.CanPublishSchema(Name))
        {
            if (IsPublished)
            {
                AddPutLink("unpublish",
                    ApiUrls.Schemas.UnpublishSchema(app, Name));
            }
            else
            {
                AddPutLink("publish",
                    ApiUrls.Schemas.PublishSchema(app, Name));
            }
        }

        if (allowUpdate)
        {
            AddPostLink("fields/add",
                ApiUrls.SchemaFields.PostField(app, Name));

            AddPutLink("fields/order",
                ApiUrls.SchemaFields.PutSchemaFieldOrdering(app, Name));

            AddPutLink("fields/ui",
                ApiUrls.SchemaFields.PutSchemaUIFields(app, Name));

            AddPutLink("update",
                ApiUrls.Schemas.PutSchema(app, Name));

            AddPutLink("update/category",
                ApiUrls.Schemas.PutCategory(app, Name));

            AddPutLink("update/rules",
                ApiUrls.Schemas.PutRules(app, Name));

            AddPutLink("update/sync",
                ApiUrls.Schemas.PutSchemaSync(app, Name));

            AddPutLink("update/urls",
                ApiUrls.Schemas.PutPreviewUrls(app, Name));
        }

        if (resources.CanUpdateSchemaScripts(Name))
        {
            AddPutLink("update/scripts",
                ApiUrls.Schemas.PutScripts(app, Name));
        }

        if (resources.CanDeleteSchema(Name))
        {
            AddDeleteLink("delete",
                ApiUrls.Schemas.DeleteSchema(app, Name));
        }

        if (Fields != null)
        {
            foreach (var nested in Fields)
            {
                nested.CreateLinks(resources, Name, allowUpdate);
            }
        }
    }
}
