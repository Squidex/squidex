// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.AspNetCore.DataProtection;
using Squidex.Infrastructure;

namespace Squidex.Web;

public class JobDownloadTokenServiceTests
{
    private readonly IDataProtectionProvider dataProtection = new EphemeralDataProtectionProvider();
    private readonly DomainId appId = DomainId.NewGuid();
    private readonly DomainId jobId = DomainId.NewGuid();
    private readonly JobDownloadTokenService sut;

    public JobDownloadTokenServiceTests()
    {
        sut = new JobDownloadTokenService(dataProtection);
    }

    [Fact]
    public void Should_accept_token_for_same_job()
    {
        var token = sut.Create(appId, jobId);

        Assert.True(sut.IsValid(appId, jobId, token));
    }

    [Fact]
    public void Should_not_accept_missing_token()
    {
        Assert.False(sut.IsValid(appId, jobId, null));
    }

    [Fact]
    public void Should_not_accept_invalid_token()
    {
        Assert.False(sut.IsValid(appId, jobId, "invalid"));
    }

    [Fact]
    public void Should_not_accept_token_for_other_job()
    {
        var token = sut.Create(appId, DomainId.NewGuid());

        Assert.False(sut.IsValid(appId, jobId, token));
    }

    [Fact]
    public void Should_not_accept_token_for_other_app()
    {
        var token = sut.Create(DomainId.NewGuid(), jobId);

        Assert.False(sut.IsValid(appId, jobId, token));
    }

    [Fact]
    public void Should_not_accept_token_from_other_purpose()
    {
        var token = dataProtection.CreateProtector("LogToken").Protect($"{appId}/{jobId}");

        Assert.False(sut.IsValid(appId, jobId, token));
    }
}
