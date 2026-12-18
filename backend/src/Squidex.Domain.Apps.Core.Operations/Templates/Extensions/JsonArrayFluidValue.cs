// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Text.Encodings.Web;
using Fluid;
using Fluid.Values;
using Squidex.Infrastructure.Json.Objects;

namespace Squidex.Domain.Apps.Core.Templates.Extensions;

public sealed class JsonArrayFluidValue(JsonArray value) : FluidValue
{
    private readonly JsonArray value = value;

    public override FluidValues Type { get; } = FluidValues.Array;

    public override bool Equals(FluidValue other)
    {
        return other is JsonArrayFluidValue array && array.value.Equals(value);
    }

    public override bool ToBooleanValue(TemplateContext context)
    {
        return true;
    }

    public override decimal ToNumberValue(TemplateContext context)
    {
        return 0;
    }

    public override object ToObjectValue(TemplateContext context)
    {
        return ObjectValue.Create(value);
    }

    public override string ToStringValue(TemplateContext context)
    {
        return value.ToString()!;
    }

    public override ValueTask<FluidValue> GetValueAsync(string name, TemplateContext context)
    {
        switch (name)
        {
            case "size":
                return NumberValue.Create(value.Count);

            case "first":
                if (value.Count > 0)
                {
                    return Create(value[0], context.Options);
                }

                break;

            case "last":
                if (value.Count > 0)
                {
                    return Create(value[^1], context.Options);
                }

                break;
        }

        return NilValue.Instance;
    }

    public override ValueTask<FluidValue> GetIndexAsync(FluidValue index, TemplateContext context)
    {
        var i = (int)index.ToNumberValue(context);

        if (i >= 0 && i < value.Count)
        {
            return Create(value[i], context.Options);
        }

        return NilValue.Instance;
    }

    public override async IAsyncEnumerable<FluidValue> EnumerateAsync(TemplateContext context)
    {
        foreach (var item in value)
        {
            yield return Create(item, context.Options);
        }
    }

    public override ValueTask WriteToAsync(IFluidOutput output, TextEncoder encoder, TemplateContext context)
    {
        output.Write(value.ToString()!);
        return default;
    }
}
