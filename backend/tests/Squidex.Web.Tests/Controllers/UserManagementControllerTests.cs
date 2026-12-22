// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Squidex.Areas.Api.Controllers.Users;
using Squidex.Domain.Users;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Commands;
using Squidex.Infrastructure.Security;
using Squidex.Shared;
using Squidex.Shared.Identity;
using Squidex.Shared.Users;

namespace Squidex.Web.Controllers;

public class UserManagementControllerTests
{
    private readonly IUserService userService = A.Fake<IUserService>();
    private readonly string targetId = "target";

    [Fact]
    public async Task Should_not_lock_user_with_more_permissions()
    {
        var sut = CreateController(PermissionIds.AdminUsersLock);

        SetupTarget(PermissionIds.Admin);

        await Assert.ThrowsAsync<DomainForbiddenException>(() => sut.LockUser(targetId));

        A.CallTo(() => userService.LockAsync(A<string>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_not_unlock_user_with_more_permissions()
    {
        var sut = CreateController(PermissionIds.AdminUsersUnlock);

        SetupTarget(PermissionIds.Admin);

        await Assert.ThrowsAsync<DomainForbiddenException>(() => sut.UnlockUser(targetId));

        A.CallTo(() => userService.UnlockAsync(A<string>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_not_delete_user_with_more_permissions()
    {
        var sut = CreateController(PermissionIds.AdminUsersDelete);

        SetupTarget(PermissionIds.Admin);

        await Assert.ThrowsAsync<DomainForbiddenException>(() => sut.DeleteUser(targetId));

        A.CallTo(() => userService.DeleteAsync(A<string>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_delete_user_without_more_permissions()
    {
        var sut = CreateController(PermissionIds.AdminUsersDelete);

        SetupTarget(PermissionIds.AdminUsersDelete);

        var result = await sut.DeleteUser(targetId);

        Assert.IsType<NoContentResult>(result);
        A.CallTo(() => userService.DeleteAsync(targetId, A<CancellationToken>._))
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_delete_user_with_more_permissions_if_caller_is_admin()
    {
        var sut = CreateController(PermissionIds.Admin);

        SetupTarget(PermissionIds.Admin);

        var result = await sut.DeleteUser(targetId);

        Assert.IsType<NoContentResult>(result);
        A.CallTo(() => userService.DeleteAsync(targetId, A<CancellationToken>._))
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_forward_to_user_service_if_user_not_found()
    {
        var sut = CreateController(PermissionIds.AdminUsersDelete);

        A.CallTo(() => userService.FindByIdAsync(targetId, A<CancellationToken>._))
            .Returns(Task.FromResult<IUser?>(null));

        A.CallTo(() => userService.DeleteAsync(targetId, A<CancellationToken>._))
            .Throws(new DomainObjectNotFoundException(targetId));

        await Assert.ThrowsAsync<DomainObjectNotFoundException>(() => sut.DeleteUser(targetId));
    }

    private void SetupTarget(string permission)
    {
        var target = A.Fake<IUser>();

        A.CallTo(() => target.Id)
            .Returns(targetId);

        A.CallTo(() => target.Claims)
            .Returns([new Claim(SquidexClaimTypes.Permissions, permission)]);

        A.CallTo(() => userService.FindByIdAsync(targetId, A<CancellationToken>._))
            .Returns(target);
    }

    private UserManagementController CreateController(string permission)
    {
        var identity = new ClaimsIdentity("Test");

        identity.AddClaim(new Claim(OpenIdClaims.Subject, "caller"));
        identity.AddClaim(new Claim(SquidexClaimTypes.Permissions, permission));

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity),
        };

        return new UserManagementController(A.Fake<ICommandBus>(), userService)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
        };
    }
}
