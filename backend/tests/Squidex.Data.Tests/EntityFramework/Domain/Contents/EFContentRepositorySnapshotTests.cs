// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Entities.Contents;
using Squidex.EntityFramework.TestHelpers;
using Squidex.Infrastructure;
using Squidex.Infrastructure.States;
using Squidex.Shared;

namespace Squidex.EntityFramework.Domain.Contents;

public abstract class EFContentRepositorySnapshotTests<TContext, TContentContext>(ISqlContentFixture<TContext, TContentContext> fixture)
    : ContentSnapshotStoreTests
    where TContext : DbContext, IDbContextWithDialect where TContentContext : ContentDbContext
{
    protected override Task<ISnapshotStore<WriteContent>> CreateSutAsync()
    {
        var sut =
            new EFContentRepository<TContext, TContentContext>(
                fixture.DbContextFactory,
                fixture.DbContextNamedFactory,
                Context.AppProvider,
                Options.Create(new ContentsOptions()));

        return Task.FromResult<ISnapshotStore<WriteContent>>(sut);
    }

    [Fact]
    public async Task Should_write_same_content_in_parallel()
    {
        var sut = await CreateSutAsync();

        for (var i = 0; i < 20; i++)
        {
            var content = CreateEntity(DomainId.NewGuid(), 0);

            await sut.WriteAsync(new SnapshotWriteJob<WriteContent>(content.Id, content, 0, EtagVersion.Empty), default);

            var writesSucceeded = 0;

            await Parallel.ForEachAsync(Enumerable.Range(0, 20), new ParallelOptions { MaxDegreeOfParallelism = 20 }, async (_, ct) =>
            {
                try
                {
                    await sut.WriteAsync(new SnapshotWriteJob<WriteContent>(content.Id, content with { Version = 1 }, 1, 0), ct);

                    Interlocked.Increment(ref writesSucceeded);
                }
                catch (InconsistentStateException)
                {
                    return;
                }
            });

            Assert.Equal(1, writesSucceeded);
        }
    }

    [Fact]
    public async Task Should_keep_references_when_content_is_updated()
    {
        var sut = await CreateSutAsync();

        var content = CreateEntity(DomainId.NewGuid(), 0);

        await sut.WriteAsync(new SnapshotWriteJob<WriteContent>(content.Id, content, 0, EtagVersion.Empty), default);
        await sut.WriteAsync(new SnapshotWriteJob<WriteContent>(content.Id, content with { Version = 1 }, 1, 0), default);

        await using var dbContext = await fixture.DbContextFactory.CreateDbContextAsync();

        Assert.Equal(3, await dbContext.Set<EFReferenceCompleteEntity>().CountAsync(x => x.FromKey == content.Id));
        Assert.Equal(3, await dbContext.Set<EFReferencePublishedEntity>().CountAsync(x => x.FromKey == content.Id));
    }
}
