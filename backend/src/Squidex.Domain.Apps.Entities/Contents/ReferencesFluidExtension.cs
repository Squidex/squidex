// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Text.Encodings.Web;
using Fluid;
using Fluid.Ast;
using Fluid.Values;
using Microsoft.Extensions.DependencyInjection;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.Rules.EnrichedEvents;
using Squidex.Domain.Apps.Core.Templates;
using Squidex.Infrastructure;
using static Parlot.Fluent.Parsers;

#pragma warning disable CA1826 // Do not use Enumerable methods on indexable collections

namespace Squidex.Domain.Apps.Entities.Contents;

public sealed class ReferencesFluidExtension(IServiceProvider serviceProvider) : IFluidExtension
{
    public void RegisterLanguageExtensions(CustomFluidParser parser, TemplateOptionsBuilder options)
    {
        AddReferenceFilter(options);

        parser.RegisterParserTag("reference",
            parser.PrimaryParser.AndSkip(ZeroOrOne(parser.CommaParser)).And(parser.PrimaryParser),
            ResolveReference);
    }

    private async ValueTask<Completion> ResolveReference((Expression Name, Expression Id) arguments, IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        if (context.GetValue("event")?.ToObjectValue(context) is not EnrichedEvent enrichedEvent)
        {
            return Completion.Normal;
        }

        var (nameArg, idArg) = arguments;

        var contentId = await idArg.EvaluateAsync(context);
        var content = await ResolveContentAsync(serviceProvider, enrichedEvent.AppId.Id, contentId, context);

        if (content != null)
        {
            var name = (await nameArg.EvaluateAsync(context)).ToStringValue(context);

            context.SetValue(name, content);
        }

        return Completion.Normal;
    }

    private void AddReferenceFilter(TemplateOptionsBuilder options)
    {
        options.AddFilter("reference", async (input, arguments, context) =>
        {
            if (context.GetValue("event")?.ToObjectValue(context) is EnrichedEvent enrichedEvent)
            {
                var content = await ResolveContentAsync(serviceProvider, enrichedEvent.AppId.Id, input, context);

                if (content == null)
                {
                    return NilValue.Instance;
                }

                return FluidValue.Create(content, context.Options);
            }

            return NilValue.Instance;
        });
    }

    private static async Task<Content?> ResolveContentAsync(IServiceProvider serviceProvider, DomainId appId, FluidValue id, TemplateContext context)
    {
        var appProvider = serviceProvider.GetRequiredService<IAppProvider>();

        var app = await appProvider.GetAppAsync(appId);

        if (app == null)
        {
            return null;
        }

        var domainId = DomainId.Create(id.ToStringValue(context));

        var contentQuery = serviceProvider.GetRequiredService<IContentQueryService>();

        var requestContext =
            Context.Admin(app).Clone(b => b
                .WithFields(null)
                .WithNoEnrichment()
                .WithUnpublished()
                .WithNoTotal());

        var contents = await contentQuery.QueryAsync(requestContext, Q.Empty.WithIds(domainId));

        return contents.FirstOrDefault();
    }
}
