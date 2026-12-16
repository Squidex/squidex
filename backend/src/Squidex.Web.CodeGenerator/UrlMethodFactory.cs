// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Text;
using Microsoft.CodeAnalysis;

namespace Squidex.Web.CodeGenerator;

internal static class UrlMethodFactory
{
    private const string BaseController = "Squidex.Web.ApiController";
    private const string RouteAttribute = "Microsoft.AspNetCore.Mvc.RouteAttribute";
    private const string FromQueryAttribute = "Microsoft.AspNetCore.Mvc.FromQueryAttribute";
    private const string ControllerSuffix = "Controller";

    private static readonly SymbolDisplayFormat TypeFormat =
        SymbolDisplayFormat.FullyQualifiedFormat
            .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static UrlMethod? Create(IMethodSymbol action, string actionRoute)
    {
        var controller = action.ContainingType;

        var prefix = GetRoutePrefix(controller);
        if (prefix == null || !controller.Name.EndsWith(ControllerSuffix, StringComparison.Ordinal))
        {
            return null;
        }

        var required = new List<string>();
        var optional = new List<string>();

        var url = new StringBuilder();
        var routeNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Absolute routes ignore the prefix.
        var route = actionRoute.StartsWith("/", StringComparison.Ordinal) ? actionRoute : $"{prefix}/{actionRoute}";

        foreach (var segment in route.Split(['/'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment[0] != '{')
            {
                url.Append('/').Append(segment);
                continue;
            }

            var name = GetParameterName(segment);
            routeNames.Add(name);

            if (segment[1] == '*')
            {
                var encodeSlashes = segment[2] != '*';

                optional.Add($"string? {name} = null");
                url.Append($"{{OptionalPath({name}, {(encodeSlashes ? "true" : "false")})}}");
            }
            else
            {
                required.Add($"{GetParameterType(action, name)} {name}");
                url.Append($"/{{Encode({name})}}");
            }
        }

        var query = new StringBuilder();

        foreach (var parameter in action.Parameters)
        {
            if (!parameter.GetAttributes().Any(x => IsAttribute(x, FromQueryAttribute)) || routeNames.Contains(parameter.Name))
            {
                continue;
            }

            var type = parameter.Type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(TypeFormat).TrimEnd('?');

            optional.Add($"{type}? {parameter.Name} = null");
            query.Append($".AddQuery(\"{parameter.Name}\", {parameter.Name})");
        }

        var controllerName = controller.Name.Substring(0, controller.Name.Length - ControllerSuffix.Length);

        // Methods cannot have the same name as their class.
        var methodName = action.Name == controllerName ? $"Get{action.Name}" : action.Name;

        return new UrlMethod(
            controllerName,
            $"{methodName}({string.Join(", ", required.Concat(optional))})",
            $"$\"{url}\"{query}");
    }

    private static string GetParameterName(string segment)
    {
        // Remove the constraints, for example: {id:long}.
        return segment.Trim('{', '}', '*').Split(':')[0];
    }

    private static string GetParameterType(IMethodSymbol action, string name)
    {
        var parameter = action.Parameters.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));

        // App and team names are nullable in many places, because they depend on the request.
        if (parameter == null || parameter.Type.SpecialType == SpecialType.System_String)
        {
            return "string?";
        }

        return parameter.Type.ToDisplayString(TypeFormat);
    }

    private static string? GetRoutePrefix(INamedTypeSymbol controller)
    {
        for (var type = controller.BaseType; type != null; type = type.BaseType)
        {
            if (type.ToDisplayString() == BaseController)
            {
                return type.GetAttributes().First(x => IsAttribute(x, RouteAttribute)).ConstructorArguments[0].Value as string;
            }
        }

        return null;
    }

    private static bool IsAttribute(AttributeData attribute, string name)
    {
        return attribute.AttributeClass?.ToDisplayString() == name;
    }
}
