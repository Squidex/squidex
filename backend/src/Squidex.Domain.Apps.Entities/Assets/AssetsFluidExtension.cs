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
using Squidex.Assets;
using Squidex.Domain.Apps.Core.Assets;
using Squidex.Domain.Apps.Core.Rules.EnrichedEvents;
using Squidex.Domain.Apps.Core.Templates;
using Squidex.Infrastructure;
using static Parlot.Fluent.Parsers;

namespace Squidex.Domain.Apps.Entities.Assets;

public sealed class AssetsFluidExtension(IServiceProvider serviceProvider) : IFluidExtension
{
    public void RegisterLanguageExtensions(CustomFluidParser parser, TemplateOptionsBuilder options)
    {
        AddAssetFilter(options);
        AddAssetTextFilter(options);

        parser.RegisterParserTag("asset",
            parser.PrimaryParser.AndSkip(ZeroOrOne(parser.CommaParser)).And(parser.PrimaryParser),
            ResolveAsset);
    }

    private async ValueTask<Completion> ResolveAsset((Expression Name, Expression Id) arguments, IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        if (context.GetValue("event")?.ToObjectValue(context) is not EnrichedEvent enrichedEvent)
        {
            return Completion.Normal;
        }

        var (nameArg, idArg) = arguments;

        var assetId = await idArg.EvaluateAsync(context);
        var asset = await ResolveAssetAsync(serviceProvider, enrichedEvent.AppId.Id, assetId, context);

        if (asset != null)
        {
            var name = (await nameArg.EvaluateAsync(context)).ToStringValue(context);

            context.SetValue(name, asset);
        }

        return Completion.Normal;
    }

    private void AddAssetFilter(TemplateOptionsBuilder options)
    {
        options.AddFilter("asset", async (input, arguments, context) =>
        {
            if (context.GetValue("event")?.ToObjectValue(context) is EnrichedEvent enrichedEvent)
            {
                var asset = await ResolveAssetAsync(serviceProvider, enrichedEvent.AppId.Id, input, context);

                if (asset == null)
                {
                    return NilValue.Instance;
                }

                return FluidValue.Create(asset, context.Options);
            }

            return NilValue.Instance;
        });
    }

    private void AddAssetTextFilter(TemplateOptionsBuilder options)
    {
        options.AddFilter("assetText", async (input, arguments, context) =>
        {
            TryGetAssetRef(input, context, out var asset);

            var encoding = arguments.At(0).ToStringValue(context)?.ToUpperInvariant();
            var encoded = await asset.GetTextAsync(encoding, serviceProvider, default);

            return StringValue.Create(encoded);
        });

        options.AddFilter("assetBlurHash", async (input, arguments, context) =>
        {
            TryGetAssetRef(input, context, out var asset);

            var options = new BlurOptions();

            var arg0 = arguments.At(0);
            var arg1 = arguments.At(1);

            if (arg0.Type == FluidValues.Number)
            {
                options.ComponentX = (int)arg0.ToNumberValue(context);
            }

            if (arg1.Type == FluidValues.Number)
            {
                options.ComponentX = (int)arg1.ToNumberValue(context);
            }

            var blur = await asset.GetBlurHashAsync(options, serviceProvider, default);

            return StringValue.Create(blur);
        });
    }

    private static bool TryGetAssetRef(FluidValue input, TemplateContext context, out AssetRef assetRef)
    {
        assetRef = default;

        if (input is not ObjectValue objectValue)
        {
            return false;
        }

        switch (objectValue.ToObjectValue(context))
        {
            case Asset asset:
                assetRef = asset.ToRef();
                return true;

            case EnrichedAssetEvent @event:
                assetRef = @event.ToRef();
                return true;
        }

        return true;
    }

    private static async Task<Asset?> ResolveAssetAsync(IServiceProvider serviceProvider, DomainId appId, FluidValue id, TemplateContext context)
    {
        var appProvider = serviceProvider.GetRequiredService<IAppProvider>();

        var app = await appProvider.GetAppAsync(appId);

        if (app == null)
        {
            return null;
        }

        var domainId = DomainId.Create(id.ToStringValue(context));

        var assetQuery = serviceProvider.GetRequiredService<IAssetQueryService>();

        var requestContext =
            Context.Admin(app).Clone(b => b
                .WithNoTotal());

        var asset = await assetQuery.FindAsync(requestContext, domainId);

        return asset;
    }
}
