// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Squidex.Areas.Api.Controllers.Apps.Models;
using Squidex.Areas.Api.Controllers.UI;
using Squidex.Areas.Api.Controllers.UI.Models;
using Squidex.Areas.Api.Controllers.Users;
using Squidex.Areas.Api.Controllers.Users.Models;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Entities;
using Squidex.Domain.Apps.Entities.Apps;
using Squidex.Domain.Apps.Entities.TestHelpers;
using Squidex.Domain.Users;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Commands;
using Squidex.Infrastructure.Json.Objects;
using Squidex.Shared.Identity;
using Squidex.Shared.Users;

namespace Squidex.Web.Controllers;

public class ControllerPermissionTests : GivenContext
{
    private readonly ICommandBus commandBus = A.Fake<ICommandBus>();
    private readonly IAppUISettings appUISettings = A.Fake<IAppUISettings>();
    private readonly IUserService userService = A.Fake<IUserService>();

    [Fact]
    public void Should_hide_client_secret_if_client_has_more_permissions()
    {
        var context = CreateContext("squidex.apps.my-app.clients.read");

        Assert.Empty(CreateClientDto(context).Secret);
    }

    [Fact]
    public void Should_provide_client_secret_if_client_does_not_have_more_permissions()
    {
        var context = CreateContext("squidex.apps.my-app.*");

        Assert.Equal("secret", CreateClientDto(context).Secret);
    }

    [Theory]
    [InlineData("dashboard.grid")]
    [InlineData("dashboard.grid.queries.name")]
    [InlineData("schemas")]
    [InlineData("schemas.my-schema.queries")]
    public async Task Should_not_set_shared_setting_without_permission(string key)
    {
        var sut = CreateUIController(CreateContext("squidex.apps.my-app.contents.*"));

        var result = await sut.PutSetting(App.Name, key, new UpdateSettingDto { Value = JsonValue.Null });

        Assert.Equal(403, Assert.IsType<StatusCodeResult>(result).StatusCode);

        A.CallTo(appUISettings)
            .MustNotHaveHappened();
    }

    [Theory]
    [InlineData("assets.queries.my query")]
    [InlineData("schemas.my-schema.queries.my query")]
    public async Task Should_set_shared_query_without_permission(string key)
    {
        var sut = CreateUIController(CreateContext("squidex.apps.my-app.contents.*"));

        var result = await sut.PutSetting(App.Name, key, new UpdateSettingDto { Value = JsonValue.Null });

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Should_set_dashboard_with_permission()
    {
        var sut = CreateUIController(CreateContext("squidex.apps.my-app.settings"));

        var result = await sut.PutSetting(App.Name, "dashboard.grid", new UpdateSettingDto { Value = JsonValue.Null });

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Should_not_grant_more_permissions_than_current_user()
    {
        var sut = CreateUserController(CreateContext("squidex.admin.users"));

        await Assert.ThrowsAsync<DomainForbiddenException>(() => sut.PostUser(new CreateUserDto { Permissions = ["squidex.admin.*"] }));
    }

    [Fact]
    public async Task Should_not_update_user_with_more_permissions()
    {
        A.CallTo(() => userService.FindByIdAsync("123", A<CancellationToken>._))
            .Returns(CreateUser("squidex.admin.*"));

        var sut = CreateUserController(CreateContext("squidex.admin.users"));

        await Assert.ThrowsAsync<DomainForbiddenException>(() => sut.PutUser("123", new UpdateUserDto { Password = "new", Permissions = [] }));
    }

    [Fact]
    public async Task Should_grant_all_permissions_as_administrator()
    {
        A.CallTo(() => userService.CreateAsync(A<string>._, A<UserValues>._, false, A<CancellationToken>._))
            .Returns(CreateUser());

        var sut = CreateUserController(CreateContext("squidex.admin.*"));

        Assert.IsType<CreatedAtActionResult>(await sut.PostUser(new CreateUserDto { Permissions = ["squidex.apps.*"] }));
    }

    [Fact]
    public void Should_hide_user_permissions_from_other_users()
    {
        var user = CreateUser("squidex.admin.*");

        var dto = UserDto.FromDomain(user, new Resources(CreateUIController(CreateContext("squidex.apps.my-app.*"))));

        Assert.Empty(dto.Permissions);
        Assert.DoesNotContain("delete", dto.Links.Keys);
    }

    private static IUser CreateUser(params string[] permissions)
    {
        var user = A.Fake<IUser>();

        A.CallTo(() => user.Id)
            .Returns("123");

        A.CallTo(() => user.Claims)
            .Returns(permissions.Select(x => new Claim(SquidexClaimTypes.Permissions, x)).ToList());

        return user;
    }

    private ClientDto CreateClientDto(Context context)
    {
        var client = new AppClient("ios", "secret") { Role = Role.Owner };

        return ClientDto.FromClient("ios", client, App, new Resources(CreateUIController(context)));
    }

    private UIController CreateUIController(Context context)
    {
        return Setup(new UIController(commandBus, Options.Create(new MyUIOptions()), appUISettings), context);
    }

    private UserManagementController CreateUserController(Context context)
    {
        return Setup(new UserManagementController(commandBus, userService), context);
    }

    private T Setup<T>(T controller, Context context) where T : ApiController
    {
        var httpContext = new DefaultHttpContext { User = context.UserPrincipal };

        httpContext.Features.Set(context);
        httpContext.Features.Set(App);

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        return controller;
    }
}
