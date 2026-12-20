// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Security.Cryptography;
using System.Text;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Security;

namespace Squidex.Domain.Apps.Entities.Contents.GraphQL.Cache;

internal static class QueryCacheScope
{
    public static DomainId Create(Context context)
    {
        var sb = new StringBuilder();

        // The cache is shared between all apps and users, but the result depends on the app, the permissions and the headers.
        sb.Append(context.App.Id);
        sb.Append('\n');
        sb.Append(context.UserPrincipal.UserOrClientId());
        sb.Append('\n');

        foreach (var permission in context.UserPermissions.ToIds().Order(StringComparer.Ordinal))
        {
            sb.Append(permission);
            sb.Append('\n');
        }

        foreach (var (key, value) in context.Headers)
        {
            sb.Append(key);
            sb.Append('=');
            sb.Append(value);
            sb.Append('\n');
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));

        return DomainId.Create(Convert.ToHexString(hash));
    }
}
