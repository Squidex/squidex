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
    private const string ControllerBase = "Squidex.Web.ApiController";
    private const string AttributeRoute = "Microsoft.AspNetCore.Mvc.RouteAttribute";
    private const string AttributeFromQuery = "Microsoft.AspNetCore.Mvc.FromQueryAttribute";
    private const string ControllerSuffix = "Controller";

    private static readonly SymbolDisplayFormat TypeFormat =
        SymbolDisplayFormat.FullyQualifiedFormat
            .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static UrlMethod? Create(IMethodSymbol action, string routeAction)
    {
        var controller = action.ContainingType;

        var routePrefix = GetRoutePrefix(controller);
        if (routePrefix == null || !controller.Name.EndsWith(ControllerSuffix, StringComparison.Ordinal))
        {
            return null;
        }

        var parametersRequired = new List<string>();
        var parametersOptional = new List<string>();

        var urlPath = new StringBuilder();
        var routeNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Absolute routes ignore the prefix.
        var routeFull = routeAction.StartsWith("/", StringComparison.Ordinal) ? routeAction : $"{routePrefix}/{routeAction}";

        foreach (var segment in routeFull.Split(['/'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment[0] != '{')
            {
                urlPath.Append('/').Append(segment);
                continue;
            }

            var name = GetParameterName(segment);
            routeNames.Add(name);

            if (segment[1] == '*')
            {
                var encodeSlashes = segment[2] != '*';

                parametersOptional.Add($"string? {name} = null");
                urlPath.Append($"{{OptionalPath({name}, {(encodeSlashes ? "true" : "false")})}}");
            }
            else
            {
                parametersRequired.Add($"{GetParameterType(action, name)} {name}");
                urlPath.Append($"/{{Encode({name})}}");
            }
        }

        var urlQuery = new StringBuilder();

        foreach (var parameter in action.Parameters)
        {
            if (!parameter.GetAttributes().Any(x => IsAttribute(x, AttributeFromQuery)) || routeNames.Contains(parameter.Name))
            {
                continue;
            }

            var type = parameter.Type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(TypeFormat).TrimEnd('?');

            parametersOptional.Add($"{type}? {parameter.Name} = null");
            urlQuery.Append($".AddQuery(\"{parameter.Name}\", {parameter.Name})");
        }

        var controllerName = controller.Name.Substring(0, controller.Name.Length - ControllerSuffix.Length);

        // Methods cannot have the same name as their class.
        var methodName = action.Name == controllerName ? $"Get{action.Name}" : action.Name;

        return new UrlMethod(
            controllerName,
            $"{methodName}({string.Join(", ", parametersRequired.Concat(parametersOptional))})",
            $"$\"{urlPath}\"{urlQuery}");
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
            if (type.ToDisplayString() == ControllerBase)
            {
                return type.GetAttributes().First(x => IsAttribute(x, AttributeRoute)).ConstructorArguments[0].Value as string;
            }
        }

        return null;
    }

    private static bool IsAttribute(AttributeData attribute, string name)
    {
        return attribute.AttributeClass?.ToDisplayString() == name;
    }
}
