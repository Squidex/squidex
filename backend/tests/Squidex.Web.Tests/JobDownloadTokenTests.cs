// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.AspNetCore.DataProtection;
using Squidex.Infrastructure;

namespace Squidex.Web;

public class JobDownloadTokenTests
{
    private readonly IDataProtectionProvider dataProtection = new EphemeralDataProtectionProvider();
    private readonly DomainId appId = DomainId.NewGuid();
    private readonly DomainId jobId = DomainId.NewGuid();

    [Fact]
    public void Should_accept_token_for_same_job()
    {
        var token = JobDownloadToken.Create(dataProtection, appId, jobId);

        Assert.True(JobDownloadToken.IsValid(dataProtection, appId, jobId, token));
    }

    [Fact]
    public void Should_not_accept_missing_token()
    {
        Assert.False(JobDownloadToken.IsValid(dataProtection, appId, jobId, null));
    }

    [Fact]
    public void Should_not_accept_invalid_token()
    {
        Assert.False(JobDownloadToken.IsValid(dataProtection, appId, jobId, "invalid"));
    }

    [Fact]
    public void Should_not_accept_token_for_other_job()
    {
        var token = JobDownloadToken.Create(dataProtection, appId, DomainId.NewGuid());

        Assert.False(JobDownloadToken.IsValid(dataProtection, appId, jobId, token));
    }

    [Fact]
    public void Should_not_accept_token_for_other_app()
    {
        var token = JobDownloadToken.Create(dataProtection, DomainId.NewGuid(), jobId);

        Assert.False(JobDownloadToken.IsValid(dataProtection, appId, jobId, token));
    }

    [Fact]
    public void Should_not_accept_token_from_other_purpose()
    {
        var token = dataProtection.CreateProtector("LogToken").Protect($"{appId}/{jobId}");

        Assert.False(JobDownloadToken.IsValid(dataProtection, appId, jobId, token));
    }
}
