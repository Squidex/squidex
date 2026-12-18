// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using OpenIddict.Abstractions;
using Squidex.Domain.Users;
using Squidex.Shared.Users;

namespace Squidex.Areas.IdentityServer.Config;

public sealed class UserTokenRevoker(IServiceProvider serviceProvider) : IUserEvents
{
    public Task OnUserAccessChangedAsync(IUser user)
    {
        return RevokeAsync(user);
    }

    public Task OnUserDeletedAsync(IUser user)
    {
        return RevokeAsync(user);
    }

    private async Task RevokeAsync(IUser user)
    {
        await using var scope = serviceProvider.CreateAsyncScope();

        var authorizationManager = scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>();

        // The authorization is checked for each request, therefore this also invalidates existing access tokens.
        await authorizationManager.RevokeBySubjectAsync(user.Id);
    }
}
