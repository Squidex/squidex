// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Squidex.Infrastructure;

namespace Squidex.Web;

public static class JobDownloadToken
{
    private const string Purpose = "JobDownload";

    public static string Create(IDataProtectionProvider dataProtection, DomainId appId, DomainId jobId)
    {
        return dataProtection.CreateProtector(Purpose).Protect(Payload(appId, jobId));
    }

    public static bool IsValid(IDataProtectionProvider dataProtection, DomainId appId, DomainId jobId, string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try
        {
            var payload = dataProtection.CreateProtector(Purpose).Unprotect(token);

            return string.Equals(payload, Payload(appId, jobId), StringComparison.Ordinal);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static string Payload(DomainId appId, DomainId jobId)
    {
        return $"{appId}/{jobId}";
    }
}
