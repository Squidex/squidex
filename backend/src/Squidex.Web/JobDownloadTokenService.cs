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

public sealed class JobDownloadTokenService(IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector protector = dataProtection.CreateProtector("JobDownload");

    public string Create(DomainId appId, DomainId jobId)
    {
        return protector.Protect(Payload(appId, jobId));
    }

    public bool IsValid(DomainId appId, DomainId jobId, string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try
        {
            var payload = protector.Unprotect(token);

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
