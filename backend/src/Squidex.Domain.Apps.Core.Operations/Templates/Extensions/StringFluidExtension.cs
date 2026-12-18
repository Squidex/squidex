// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Fluid;
using Fluid.Values;
using Squidex.Infrastructure;
using Squidex.Text;

namespace Squidex.Domain.Apps.Core.Templates.Extensions;

public sealed class StringFluidExtension : IFluidExtension
{
    private static readonly FilterDelegate Slugify = (input, arguments, context) =>
    {
        if (input is StringValue value)
        {
            var result = value.ToStringValue(context).Slugify();

            return StringValue.Create(result);
        }

        return input;
    };

    private static readonly FilterDelegate Escape = (input, arguments, context) =>
    {
        return StringValue.Create(input.ToStringValue(context).JsonEscape());
    };

    private static readonly FilterDelegate Markdown2Text = (input, arguments, context) =>
    {
        return StringValue.Create(input.ToStringValue(context).Markdown2Text());
    };

    private static readonly FilterDelegate Html2Text = (input, arguments, context) =>
    {
        return StringValue.Create(input.ToStringValue(context).Html2Text());
    };

    private static readonly FilterDelegate Trim = (input, arguments, context) =>
    {
        return StringValue.Create(input.ToStringValue(context).Trim());
    };

    private static readonly FilterDelegate MD5 = (input, arguments, context) =>
    {
        return StringValue.Create(input.ToStringValue(context).ToMD5());
    };

    private static readonly FilterDelegate Sha256 = (input, arguments, context) =>
    {
        return StringValue.Create(input.ToStringValue(context).ToSha256());
    };

    public void RegisterLanguageExtensions(CustomFluidParser parser, TemplateOptionsBuilder options)
    {
        options.AddFilter("escape", Escape);
        options.AddFilter("html2text", Html2Text);
        options.AddFilter("markdown2text", Markdown2Text);
        options.AddFilter("md5", MD5);
        options.AddFilter("sha256", Sha256);
        options.AddFilter("slugify", Slugify);
        options.AddFilter("trim", Trim);
    }
}
