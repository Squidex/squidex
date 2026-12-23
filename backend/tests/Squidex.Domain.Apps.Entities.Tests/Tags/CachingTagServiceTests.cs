// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Squidex.Caching;
using Squidex.Domain.Apps.Core.Tags;
using Squidex.Domain.Apps.Entities.TestHelpers;
using Squidex.Infrastructure;
using Squidex.Messaging;

namespace Squidex.Domain.Apps.Entities.Tags;

public class CachingTagServiceTests : GivenContext
{
    private readonly ITagService inner = A.Fake<ITagService>();
    private readonly TagCacheOptions options = new TagCacheOptions { CacheDuration = TimeSpan.FromMinutes(5) };
    private readonly string group = TagGroups.Assets;
    private readonly CachingTagService sut;

    public CachingTagServiceTests()
    {
        A.CallTo(() => inner.GetExportableTagsAsync(AppId.Id, group, CancellationToken))
            .Returns(CreateExport("id1", "tag1"));

        A.CallTo(() => inner.GetTagsAsync(AppId.Id, group, CancellationToken))
            .Returns(new TagsSet(new Dictionary<string, int> { ["tag1"] = 1 }, 1));

        var cache = new ReplicatedCache(new MemoryCache(Options.Create(new MemoryCacheOptions())), A.Fake<IMessageBus>());

        sut = new CachingTagService(inner, cache, Options.Create(options));
    }

    [Fact]
    public async Task Should_return_tag_names_from_cache()
    {
        var names1 = await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id1"), CancellationToken);
        var names2 = await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id1"), CancellationToken);

        Assert.Equal("tag1", names1["id1"]);
        Assert.Equal("tag1", names2["id1"]);

        A.CallTo(() => inner.GetExportableTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Should_reload_tag_names_if_id_is_unknown()
    {
        await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id1"), CancellationToken);

        A.CallTo(() => inner.GetExportableTagsAsync(AppId.Id, group, CancellationToken))
            .Returns(CreateExport("id2", "tag2"));

        var names = await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id2"), CancellationToken);

        Assert.Equal("tag2", names["id2"]);

        A.CallTo(() => inner.GetExportableTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedTwiceExactly();
    }

    [Fact]
    public async Task Should_return_tags_from_cache()
    {
        var tags1 = await sut.GetTagsAsync(AppId.Id, group, CancellationToken);
        var tags2 = await sut.GetTagsAsync(AppId.Id, group, CancellationToken);

        Assert.Same(tags1, tags2);

        A.CallTo(() => inner.GetTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Should_invalidate_cache_if_tags_are_updated()
    {
        await sut.GetTagsAsync(AppId.Id, group, CancellationToken);
        await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id1"), CancellationToken);

        await sut.UpdateAsync(AppId.Id, group, new Dictionary<string, int> { ["id1"] = 1 }, CancellationToken);

        await sut.GetTagsAsync(AppId.Id, group, CancellationToken);
        await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id1"), CancellationToken);

        A.CallTo(() => inner.GetTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedTwiceExactly();
        A.CallTo(() => inner.GetExportableTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedTwiceExactly();
    }

    [Fact]
    public async Task Should_invalidate_cache_if_tag_is_renamed()
    {
        await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id1"), CancellationToken);

        await sut.RenameTagAsync(AppId.Id, group, "tag1", "tag2", CancellationToken);

        await sut.GetTagNamesAsync(AppId.Id, group, HashSet.Of("id1"), CancellationToken);

        A.CallTo(() => inner.GetExportableTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedTwiceExactly();
    }

    [Fact]
    public async Task Should_invalidate_cache_if_tag_ids_are_requested()
    {
        await sut.GetTagsAsync(AppId.Id, group, CancellationToken);

        await sut.GetTagIdsAsync(AppId.Id, group, HashSet.Of("tag3"), CancellationToken);

        await sut.GetTagsAsync(AppId.Id, group, CancellationToken);

        A.CallTo(() => inner.GetTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedTwiceExactly();
    }

    [Fact]
    public async Task Should_not_cache_if_disabled()
    {
        options.CacheDuration = TimeSpan.Zero;

        await sut.GetTagsAsync(AppId.Id, group, CancellationToken);
        await sut.GetTagsAsync(AppId.Id, group, CancellationToken);

        A.CallTo(() => inner.GetTagsAsync(AppId.Id, group, CancellationToken))
            .MustHaveHappenedTwiceExactly();
    }

    private static TagsExport CreateExport(string id, string name)
    {
        return new TagsExport
        {
            Tags = new Dictionary<string, Tag>
            {
                [id] = new Tag { Name = name, Count = 1 },
            },
        };
    }
}
