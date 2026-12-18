// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Squidex.Areas.Api.Controllers;
using Squidex.Infrastructure;

namespace Squidex.Web;

public class ApiUrlsTests
{
    public static readonly TheoryData<string> Values = new TheoryData<string>
    {
        "my-app",
        "with space",
        "a/b",
        "ümlaut",
        "a?b&c=d#e",
        "50%+1",
        "(a)!*'@:$,;~",
    };

    [Theory]
    [MemberData(nameof(Values))]
    public async Task Should_create_same_urls_as_link_generator(string value)
    {
        await using var app = await CreateAppAsync();

        var linkGenerator = app.Services.GetRequiredService<LinkGenerator>();

        var urlsExpected = new Dictionary<string, string?>();
        var urlsActual = new Dictionary<string, string?>();

        foreach (var endpoint in GetApiEndpoints(app))
        {
            var pattern = endpoint.RoutePattern;
            var action = endpoint.Metadata.GetRequiredMetadata<ControllerActionDescriptor>();

            // Two actions have the same name, therefore the link generator can only resolve one of them.
            if (action.ActionName == nameof(ApiUrls.Rules.Simulate))
            {
                continue;
            }

            var method = FindMethod(action, pattern);
            var methodArgs = method.GetParameters().Select(x => CreateValue(x, pattern, value)).ToArray();

            var routeValues = new RouteValueDictionary { ["area"] = "api" };

            foreach (var (parameter, arg) in method.GetParameters().Zip(methodArgs))
            {
                if (arg != null)
                {
                    routeValues[parameter.Name!] = arg;
                }
            }

            var key = $"{action.ControllerName}.{action.ActionName}: {pattern.RawText}";

            urlsExpected[key] = linkGenerator.GetPathByAction(action.ActionName, action.ControllerName, routeValues);
            urlsActual[key] = (string?)method.Invoke(null, methodArgs);
        }

        Assert.NotEmpty(urlsActual);
        Assert.Equal(urlsExpected, urlsActual);
    }

    [Fact]
    public void Should_omit_optional_path_if_not_set()
    {
        var url = ApiUrls.AssetContent.GetAssetContentBySlug("my-app", "my-asset");

        Assert.Equal("/api/assets/my-app/my-asset", url);
    }

    [Fact]
    public void Should_add_query_values()
    {
        var url = ApiUrls.Rules.PutRuleRun("my-app", DomainId.Create("42"), true, "a b");

        Assert.Equal("/api/apps/my-app/rules/42/run?fromSnapshots=true&reference=a%20b", url);
    }

    [Fact]
    public void Should_create_urls_for_actions_with_same_name()
    {
        Assert.Equal("/api/apps/my-app/rules/simulate", ApiUrls.Rules.Simulate("my-app"));
        Assert.Equal("/api/apps/my-app/rules/42/simulate", ApiUrls.Rules.Simulate("my-app", DomainId.Create("42")));
    }

    [Fact]
    public void Should_throw_exception_if_required_value_is_null()
    {
        Assert.Throws<ArgumentNullException>(() => ApiUrls.Assets.GetAssets(null));
    }

    private static async Task<WebApplication> CreateAppAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();

        builder.Configuration["urls"] = "http://127.0.0.1:0";

        builder.Services.AddControllers()
            .ConfigureApplicationPartManager(manager =>
            {
                manager.ApplicationParts.Clear();
                manager.ApplicationParts.Add(new AssemblyPart(typeof(ApiUrls).Assembly));
            });

        var app = builder.Build();

        // The endpoints are only available for the link generator when the app has been started.
        app.MapControllers();
        await app.StartAsync();

        return app;
    }

    private static IEnumerable<RouteEndpoint> GetApiEndpoints(WebApplication app)
    {
        return app.Services.GetServices<EndpointDataSource>().SelectMany(x => x.Endpoints).OfType<RouteEndpoint>()
            .Where(x => x.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerTypeInfo.IsAssignableTo(typeof(ApiController)) == true);
    }

    private static MethodInfo FindMethod(ControllerActionDescriptor action, RoutePattern pattern)
    {
        var methodClass = typeof(ApiUrls).GetNestedType(action.ControllerName);
        Assert.True(methodClass != null, $"No class for {action.ControllerName}.");

        var methodName = action.ActionName == action.ControllerName ? $"Get{action.ActionName}" : action.ActionName;

        var method = methodClass.GetMethods()
            .Where(x => x.Name == methodName)
            .SingleOrDefault(x => pattern.Parameters.All(p => x.GetParameters().Any(m => m.Name == p.Name)));
        Assert.True(method != null, $"No method for {action.ControllerName}.{action.ActionName}.");

        return method;
    }

    private static object? CreateValue(ParameterInfo parameter, RoutePattern pattern, string value)
    {
        if (pattern.GetParameter(parameter.Name!) == null)
        {
            return null;
        }

        if (parameter.ParameterType == typeof(string))
        {
            return value;
        }

        if (parameter.ParameterType == typeof(DomainId))
        {
            return DomainId.Create(value);
        }

        if (parameter.ParameterType == typeof(DateOnly))
        {
            return new DateOnly(2026, 12, 16);
        }

        if (parameter.ParameterType == typeof(Guid))
        {
            return new Guid("11111111-1111-1111-1111-111111111111");
        }

        return Convert.ChangeType(42, parameter.ParameterType, CultureInfo.InvariantCulture);
    }
}
