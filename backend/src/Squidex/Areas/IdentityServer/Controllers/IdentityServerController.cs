// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Squidex.Hosting;
using Squidex.Web;

namespace Squidex.Areas.IdentityServer.Controllers;

[Area("IdentityServer")]
[Route(Constants.PrefixIdentityServer)]
public abstract class IdentityServerController : Controller
{
    public SignInManager<IdentityUser> SignInManager
    {
        get => HttpContext.RequestServices.GetRequiredService<SignInManager<IdentityUser>>();
    }

    protected IActionResult RedirectToReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return Redirect("~/../");
        }

        // Rejects URLs like //host, which are relative for .NET but lead to another host in the browser.
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        if (!Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri) || !uri.Scheme.StartsWith("http", StringComparison.Ordinal))
        {
            return Redirect("~/../");
        }

        var urlGenerator = HttpContext.RequestServices.GetRequiredService<IUrlGenerator>();

        if (urlGenerator.IsAllowedHost(uri))
        {
            return Redirect(returnUrl);
        }

        return Redirect("~/../");
    }
}
