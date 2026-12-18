// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Fluid;
using Fluid.Values;
using Squidex.Infrastructure;

namespace Squidex.Domain.Apps.Core.Templates;

public sealed class FluidTemplateEngine : ITemplateEngine
{
    private readonly CustomFluidParser parser = new CustomFluidParser();
    private readonly TemplateOptions options;

    public FluidTemplateEngine(IEnumerable<IFluidExtension> extensions)
    {
        var builder =
            new TemplateOptionsBuilder()
                .WithModelNamesComparer(StringComparer.OrdinalIgnoreCase);

        foreach (var extension in extensions)
        {
            extension.RegisterLanguageExtensions(parser, builder);
        }

        builder.AddValueConverter(value =>
        {
            if (value is RefTokenType tokenType)
            {
                return StringValue.Create(tokenType.ToString().ToLowerInvariant());
            }

            if (value?.GetType().IsEnum == true)
            {
                return StringValue.Create(value.ToString());
            }

            return null;
        });

        options = builder.Build();
    }

    public async Task<string> RenderAsync(string template, TemplateVars variables)
    {
        Guard.NotNull(variables);

        if (!parser.TryParse(template, out var parsed, out var error))
        {
            throw new TemplateParseException(template, error);
        }

        var context = new TemplateContext(options);

        foreach (var (key, value) in variables)
        {
            context.SetValue(key, value);
        }

        var result = await parsed.RenderAsync(context);

        return result;
    }
}
