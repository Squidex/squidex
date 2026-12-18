// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Fluid;
using Fluid.Accessors;
using Fluid.Values;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Domain.Apps.Core.Templates.Extensions;

public sealed class ContentFluidExtension : IFluidExtension
{
    public void RegisterLanguageExtensions(CustomFluidParser parser, TemplateOptionsBuilder options)
    {
        options.AddValueConverter(source =>
        {
            switch (source)
            {
                case ContentData d:
                    return ObjectValue.Create(d);
                case ContentFieldData f:
                    return ObjectValue.Create(f);
                case JsonArray a:
                    return new JsonArrayFluidValue(a);
                case JsonObject o:
                    return ObjectValue.Create(o);
                case JsonValue v:
                    switch (v.Value)
                    {
                        case null:
                            return NilValue.Instance;
                        case bool b:
                            return BooleanValue.Create(b);
                        case double n:
                            return NumberValue.Create(n.ToRoundedDecimal());
                        case string s:
                            return StringValue.Create(s);
                        case JsonArray a:
                            return new JsonArrayFluidValue(a);
                        case JsonObject o:
                            return ObjectValue.Create(o);
                    }

                    ThrowHelper.InvalidOperationException();
                    break;
            }

            return null;
        });

        options.ConfigureMemberAccess(x => x.Register<ContentData>("*", new DelegateAccessor<ContentData, object?>((source, name, context) =>
        {
            return source.GetValueOrDefault(name);
        })));

        options.ConfigureMemberAccess(x => x.Register<ContentFieldData>("*", new DelegateAccessor<ContentFieldData, object?>((source, name, context) =>
        {
            return source.GetValueOrDefault(name);
        })));

        options.ConfigureMemberAccess(x => x.Register<JsonObject>("*", new DelegateAccessor<JsonObject, object?>((source, name, context) =>
        {
            return source.GetValueOrDefault(name);
        })));
    }
}
