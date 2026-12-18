// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Fluid;
using Fluid.Values;
using Squidex.Domain.Apps.Core.Rules.EnrichedEvents;
using Squidex.Domain.Apps.Core.Templates;
using Squidex.Infrastructure;
using Squidex.Text;

namespace Squidex.Domain.Apps.Core.HandleRules.Extensions;

public sealed class EventFluidExtensions(IUrlGenerator urlGenerator) : IFluidExtension
{
    public void RegisterLanguageExtensions(CustomFluidParser parser, TemplateOptionsBuilder options)
    {
        options.AddFilter("contentUrl", ContentUrl);
        options.AddFilter("assetContentUrl", AssetContentUrl);
        options.AddFilter("assetContentAppUrl", AssetContentUrl);
        options.AddFilter("assetContentSlugUrl", AssetContentSlugUrl);
    }

    private ValueTask<FluidValue> ContentUrl(FluidValue input, FilterArguments arguments, TemplateContext context)
    {
        FluidValue TryResolveId(TemplateContext context, DomainId id)
        {
            if (context.GetValue("event")?.ToObjectValue(context) is EnrichedContentEvent contentEvent)
            {
                var url = urlGenerator.ContentUI(contentEvent.AppId, contentEvent.SchemaId, id);

                return StringValue.Create(url);
            }

            return EmptyValue.Instance;
        }

        var value = input.ToObjectValue(context);

        switch (value)
        {
            case DomainId id:
                return TryResolveId(context, id);

            case string id:
                return TryResolveId(context, DomainId.Create(id));

            case EnrichedContentEvent contentEvent:
                {
                    var result = urlGenerator.ContentUI(contentEvent.AppId, contentEvent.SchemaId, contentEvent.Id);

                    return StringValue.Create(result);
                }
        }

        return EmptyValue.Instance;
    }

    private ValueTask<FluidValue> AssetContentUrl(FluidValue input, FilterArguments arguments, TemplateContext context)
    {
        FluidValue TryResolveId(TemplateContext context, string id)
        {
            if (context.GetValue("event")?.ToObjectValue(context) is EnrichedEvent enrichedEvent)
            {
                var result = urlGenerator.AssetContent(enrichedEvent.AppId, id);

                return StringValue.Create(result);
            }

            return EmptyValue.Instance;
        }

        var value = input.ToObjectValue(context);

        switch (value)
        {
            case DomainId id:
                return TryResolveId(context, id.ToString());

            case string id:
                return TryResolveId(context, id);

            case EnrichedAssetEvent assetEvent:
                {
                    var result = urlGenerator.AssetContent(assetEvent.AppId, assetEvent.Id.ToString());

                    return StringValue.Create(result);
                }
        }

        return EmptyValue.Instance;
    }

    private ValueTask<FluidValue> AssetContentSlugUrl(FluidValue input, FilterArguments arguments, TemplateContext context)
    {
        FluidValue TryResolveSlug(TemplateContext context, string slug)
        {
            if (context.GetValue("event")?.ToObjectValue(context) is EnrichedEvent enrichedEvent)
            {
                var result = urlGenerator.AssetContent(enrichedEvent.AppId, slug.Slugify());

                return StringValue.Create(result);
            }

            return EmptyValue.Instance;
        }

        var value = input.ToObjectValue(context);

        switch (value)
        {
            case string s:
                return TryResolveSlug(context, s);

            case EnrichedAssetEvent assetEvent:
                {
                    var result = urlGenerator.AssetContent(assetEvent.AppId, assetEvent.FileName.Slugify());

                    return StringValue.Create(result);
                }
        }

        return EmptyValue.Instance;
    }
}
