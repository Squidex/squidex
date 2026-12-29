// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.CLI.Commands.Implementation.AI;
using Squidex.Domain.Apps.Core.ValidateContent;
using Squidex.Domain.Apps.Entities;
using Squidex.Domain.Apps.Entities.Apps.Templates;
using Squidex.Domain.Apps.Entities.Contents;
using Squidex.Domain.Apps.Entities.Contents.Counter;
using Squidex.Domain.Apps.Entities.Contents.Queries;
using Squidex.Domain.Apps.Entities.Contents.Queries.Steps;
using Squidex.Domain.Apps.Entities.Contents.Text;
using Squidex.Domain.Apps.Entities.Contents.Text.Extraction;
using Squidex.Domain.Apps.Entities.Contents.Text.Rebuild;
using Squidex.Domain.Apps.Entities.Contents.Validation;
using Squidex.Domain.Apps.Entities.History;
using Squidex.Domain.Apps.Entities.Search;
using Squidex.Infrastructure.Commands;
using Squidex.Infrastructure.EventSourcing;

namespace Squidex.Config.Domain;

public static class ContentsServices
{
    public static void AddSquidexContents(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<ContentsOptions>(config,
            "contents");

        services.Configure<TemplatesOptions>(config,
            "templates");

        services.AddHttpClient("Templates");

        services.AddSingletonAs(c => new Lazy<IContentQueryService>(c.GetRequiredService<IContentQueryService>))
            .AsSelf();

        services.AddSingletonAs<ContentQueryParser>()
            .AsSelf();

        services.AddTransientAs<CounterService>()
            .As<ICounterService>().As<IDeleter>();

        services.AddSingletonAs<ContentCache>()
            .As<IContentCache>();

        services.AddSingletonAs<DefaultValidatorsFactory>()
            .As<IValidatorsFactory>();

        services.AddSingletonAs<DependencyValidatorsFactory>()
            .As<IValidatorsFactory>();

        services.AddSingletonAs<ContentHistoryEventsCreator>()
            .As<IHistoryEventsCreator>();

        if (config.GetValue<TimeSpan>("caching:contents:cacheDuration") > TimeSpan.Zero)
        {
            services.Configure<ContentQueryCacheOptions>(config,
                "caching:contents");

            services.AddSingletonAs<ContentQueryService>()
                .AsSelf();

            services.AddSingletonAs(c => ActivatorUtilities.CreateInstance<CachingContentQueryService>(c, c.GetRequiredService<ContentQueryService>()))
                .As<IContentQueryService>().As<ICommandMiddleware>();
        }
        else
        {
            services.AddSingletonAs<ContentQueryService>()
                .As<IContentQueryService>();
        }

        services.AddSingletonAs<ConvertData>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<CalculatePreviewText>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<CalculateTokens>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<EnrichForCaching>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<EnrichWithSchema>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<EnrichWithWorkflows>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<ResolveAssets>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<ResolveReferences>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<ScriptContent>()
            .As<IContentEnricherStep>();

        services.AddSingletonAs<ContentEnricher>()
            .As<IContentEnricher>();

        services.AddSingletonAs<ContentLoader>()
            .As<IContentLoader>();

        services.AddSingletonAs<DynamicContentWorkflows>()
            .AsOptional<IContentWorkflows>();

        services.AddSingletonAs<DefaultWorkflowsValidator>()
            .AsOptional<IWorkflowsValidator>();

        services.AddSingletonAs<TextIndexingProcess>()
            .AsSelf().As<IEventConsumer>();

        services.AddSingletonAs<TextIndexExtraction>()
            .AsSelf();

        services.AddSingletonAs<TextIndexRebuildCoordinator>()
            .AsSelf();

        services.AddSingletonAs<TextExtractor>()
            .AsSelf();

        services.AddSingletonAs<ScriptTextExtractionStrategy>()
            .As<ITextExtractionStrategy>();

        services.AddSingletonAs<SchemaTextExtractionStrategy>()
            .As<ITextExtractionStrategy>();

        services.AddSingletonAs<SearchPathsFieldTextStrategy>()
            .As<ITextFieldStrategy>();

        services.AddSingletonAs<RichTextFieldTextStrategy>()
            .As<ITextFieldStrategy>();

        services.AddSingletonAs<ArrayFieldTextStrategy>()
            .As<ITextFieldStrategy>();

        services.AddSingletonAs<ComponentTextStrategy>()
            .As<ITextFieldStrategy>();

        services.AddSingletonAs<JsonTextStrategy>()
            .As<ITextFieldStrategy>();

        services.AddSingletonAs<MarkdownTextNormalizer>()
            .As<ITextNormalizer>();

        services.AddSingletonAs<HtmlTextNormalizer>()
            .As<ITextNormalizer>();

        services.AddSingletonAs<NoiseTextNormalizer>()
            .As<ITextNormalizer>();

        services.AddSingletonAs<ContentsSearchSource>()
            .As<ISearchSource>();

        services.AddSingletonAs<TemplateDownloader>()
            .AsSelf();

        services.AddSingletonAs<TemplatesClient>()
            .AsSelf();

        services.AddSingletonAs<SessionFactory>()
            .AsSelf();

        services.AddSingletonAs<SchemaAIGenerator>()
            .AsSelf();

        services.AddSingletonAs<AIQueryCache>()
            .As<IQueryCache>();
    }
}
