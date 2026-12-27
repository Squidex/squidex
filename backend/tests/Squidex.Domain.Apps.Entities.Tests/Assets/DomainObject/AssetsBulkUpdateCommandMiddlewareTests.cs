// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Squidex.Domain.Apps.Entities.Assets.Commands;
using Squidex.Domain.Apps.Entities.TestHelpers;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Commands;
using Squidex.Shared;

namespace Squidex.Domain.Apps.Entities.Assets.DomainObject;

public class AssetsBulkUpdateCommandMiddlewareTests : GivenContext
{
    private readonly IContextProvider contextProvider = A.Fake<IContextProvider>();
    private readonly ICommandBus commandBus = A.Dummy<ICommandBus>();
    private readonly ILogger<AssetsBulkUpdateCommandMiddleware> log = A.Fake<ILogger<AssetsBulkUpdateCommandMiddleware>>();
    private readonly AssetsBulkUpdateCommandMiddleware sut;

    public AssetsBulkUpdateCommandMiddlewareTests()
    {
        A.CallTo(() => log.IsEnabled(A<LogLevel>._))
            .Returns(true);

        sut = new AssetsBulkUpdateCommandMiddleware(contextProvider, log);
    }

    [Fact]
    public async Task Should_do_nothing_if_jobs_is_null()
    {
        var command = new BulkUpdateAssets();

        var actual = await PublishAsync(command);

        Assert.Empty(actual);
    }

    [Fact]
    public async Task Should_do_nothing_if_jobs_is_empty()
    {
        var command = new BulkUpdateAssets { Jobs = [] };

        var actual = await PublishAsync(command);

        Assert.Empty(actual);
    }

    [Fact]
    public async Task Should_annotate_asset()
    {
        SetupContext(PermissionIds.AppAssetsUpdate);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Annotate, id, fileName: "file");

        var actual = await PublishAsync(command);

        Assert.Single(actual);
        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception == null);

        A.CallTo(() => commandBus.PublishAsync(A<AnnotateAsset>.That.Matches(x => x.AssetId == id && x.FileName == "file"), A<CancellationToken>._))
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_throw_security_exception_if_user_has_no_permission_for_annotating()
    {
        SetupContext(PermissionIds.AppAssetsRead);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Move, id);

        var actual = await PublishAsync(command);

        Assert.Single(actual);
        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception is DomainForbiddenException);

        A.CallTo(() => commandBus.PublishAsync(A<ICommand>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_move_asset()
    {
        SetupContext(PermissionIds.AppAssetsUpdate);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Move, id);

        var actual = await PublishAsync(command);

        Assert.Single(actual);
        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception == null);

        A.CallTo(() => commandBus.PublishAsync(A<MoveAsset>.That.Matches(x => x.AssetId == id), A<CancellationToken>._))
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_throw_security_exception_if_user_has_no_permission_for_moving()
    {
        SetupContext(PermissionIds.AppAssetsRead);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Move, id);

        var actual = await PublishAsync(command);

        Assert.Single(actual);
        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception is DomainForbiddenException);

        A.CallTo(() => commandBus.PublishAsync(A<ICommand>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_delete_asset()
    {
        SetupContext(PermissionIds.AppAssetsDelete);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Delete, id);

        var actual = await PublishAsync(command);

        Assert.Single(actual);
        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception == null);

        A.CallTo(() => commandBus.PublishAsync(
                A<DeleteAsset>.That.Matches(x => x.AssetId == id), A<CancellationToken>._))
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_throw_security_exception_if_user_has_no_permission_for_deletion()
    {
        SetupContext(PermissionIds.AppAssetsRead);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Delete, id: id);

        var actual = await PublishAsync(command);

        Assert.Single(actual);
        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception is DomainForbiddenException);

        A.CallTo(() => commandBus.PublishAsync(A<ICommand>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_enrich_commands_before_they_are_published()
    {
        SetupContext(PermissionIds.AppAssetsDelete);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Delete, id);

        command.Actor = User;
        command.User = new ClaimsPrincipal();

        await PublishAsync(command);

        A.CallTo(() => commandBus.PublishAsync(
                A<DeleteAsset>.That.Matches(x => x.FromBulk && x.Actor == User && x.User == command.User), A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Should_log_unexpected_exception()
    {
        SetupContext(PermissionIds.AppAssetsDelete);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Delete, id);

        var exception = new InvalidOperationException();

        A.CallTo(() => commandBus.PublishAsync(A<ICommand>._, A<CancellationToken>._))
            .Throws(exception);

        var actual = await PublishAsync(command);

        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception == exception);
        Assert.Equal(1, CountLogs());
    }

    [Fact]
    public async Task Should_not_log_domain_exception()
    {
        SetupContext(PermissionIds.AppAssetsDelete);

        var id = DomainId.NewGuid();

        var command = BulkCommand(BulkUpdateAssetType.Delete, id);

        var exception = new DomainException("Expected");

        A.CallTo(() => commandBus.PublishAsync(A<ICommand>._, A<CancellationToken>._))
            .Throws(exception);

        var actual = await PublishAsync(command);

        Assert.Single(actual, x => x.JobIndex == 0 && x.Id == id && x.Exception == exception);
        Assert.Equal(0, CountLogs());
    }

    private int CountLogs()
    {
        return Fake.GetCalls(log).Count(x => x.Method.Name == nameof(ILogger.Log));
    }

    private async Task<BulkUpdateResult> PublishAsync(ICommand command)
    {
        var context = new CommandContext(command, commandBus);

        await sut.HandleAsync(context, CancellationToken);

        return (context.PlainResult as BulkUpdateResult)!;
    }

    private BulkUpdateAssets BulkCommand(BulkUpdateAssetType type, DomainId id, string? fileName = null)
    {
        return new BulkUpdateAssets
        {
            AppId = AppId,
            Jobs =
            [
                new BulkUpdateJob
                {
                    Type = type,
                    Id = id,
                    FileName = fileName,
                },
            ],
        };
    }

    private Context SetupContext(string id)
    {
        var requestContext = CreateContext(false, PermissionIds.ForApp(id, AppId.Name).Id);

        // Assign instead of configuring the getter, so that the fake keeps the value like the real
        // provider does. The middleware replaces the context, because it is immutable.
        contextProvider.Context = requestContext;

        return requestContext;
    }
}
