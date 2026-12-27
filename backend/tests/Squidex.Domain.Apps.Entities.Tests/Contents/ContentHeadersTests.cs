// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core;
using Squidex.Domain.Apps.Entities.TestHelpers;

namespace Squidex.Domain.Apps.Entities.Contents;

public class ContentHeadersTests : GivenContext
{
    [Fact]
    public void Should_not_return_partitions_if_header_is_not_set()
    {
        var actual = ApiContext.Partitions();

        Assert.Null(actual);
    }

    [Fact]
    public void Should_return_wildcard_if_header_is_wildcard()
    {
        var actual = ApiContext.Clone(b => b.WithPartitions(["*"])).Partitions();

        Assert.Equal(PartitionKey.Wildcard, actual);
    }

    [Fact]
    public void Should_return_requested_partition_from_header()
    {
        var actual = ApiContext.Clone(b => b.WithPartitions(["market=ch", " language = de "])).Partitions();

        Assert.Equal("language=de;market=ch", actual?.ToString());
    }

    [Fact]
    public void Should_return_requested_partition_from_header_with_full_key()
    {
        var actual = ApiContext.Clone(b => b.WithPartitions(["market=ch;language=de"])).Partitions();

        Assert.Equal("language=de;market=ch", actual?.ToString());
    }

    [Fact]
    public void Should_use_last_value_of_dimension()
    {
        var actual = ApiContext.Clone(b => b.WithPartitions(["market=ch", "Market=de"])).Partitions();

        Assert.Equal("market=de", actual?.ToString());
    }

    [Theory]
    [InlineData("", SearchScope.All)]
    [InlineData("1", SearchScope.All)]
    [InlineData("true", SearchScope.All)]
    [InlineData("0", SearchScope.Published)]
    [InlineData("false", SearchScope.Published)]
    public void Should_return_scope_from_unpublished_header(string value, SearchScope expected)
    {
        var actual = ApiContext.Clone(b => b.SetHeader(ContentHeaders.KeyUnpublished, value)).Scope();

        Assert.Equal(expected, actual);
    }
}
