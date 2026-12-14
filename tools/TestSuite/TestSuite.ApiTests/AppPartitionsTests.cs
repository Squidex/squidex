// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.ClientLibrary;
using TestSuite.Fixtures;

#pragma warning disable SA1300 // Element should begin with upper-case letter
#pragma warning disable SA1507 // Code should not contain multiple blank lines in a row

namespace TestSuite.ApiTests;

public sealed class AppPartitionsTests(ClientFixture fixture) : IClassFixture<ClientFixture>
{
    public ClientFixture _ { get; } = fixture;

    [Fact]
    public async Task Should_add_partition()
    {
        // STEP 0: Create app.
        var (app, _) = await _.PostAppAsync();


        // STEP 1: Add partition.
        var createRequest = new AddAppPartitionDto
        {
            Key = "regional",
            Name = "Regional",
        };

        var partitions_1 = await app.Apps.PostPartitionAsync(createRequest);
        var partition_1 = partitions_1.Items.Find(x => x.Key == "regional");

        Assert.Equal("Regional", partition_1?.Name);

        await Verify(partitions_1);
    }

    [Fact]
    public async Task Should_not_add_partition_with_reserved_key()
    {
        // STEP 0: Create app.
        var (app, _) = await _.PostAppAsync();


        // STEP 1: Add partition.
        var createRequest = new AddAppPartitionDto
        {
            Key = "language",
        };

        var ex = await Assert.ThrowsAnyAsync<SquidexException>(() =>
        {
            return app.Apps.PostPartitionAsync(createRequest);
        });

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Should_not_add_partition_with_duplicate_key()
    {
        // STEP 0: Create app.
        var (app, _) = await _.PostAppAsync();


        // STEP 1: Add partition.
        await AddPartitionAsync(app, "regional");


        // STEP 2: Add partition with the same key.
        var createRequest = new AddAppPartitionDto
        {
            Key = "regional",
        };

        var ex = await Assert.ThrowsAnyAsync<SquidexException>(() =>
        {
            return app.Apps.PostPartitionAsync(createRequest);
        });

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Should_update_partition()
    {
        // STEP 0: Create app.
        var (app, _) = await _.PostAppAsync();


        // STEP 1: Add partition.
        await AddPartitionAsync(app, "regional");


        // STEP 2: Update partition.
        var updateRequest = new UpdateAppPartitionDto
        {
            Name = "Regional",
            Dimensions =
            [
                new AppPartitionDimensionDto
                {
                    Key = "language",
                    IsLanguage = true,
                },
                new AppPartitionDimensionDto
                {
                    Key = "market",
                    Name = "Market",
                    Values =
                    [
                        new AppPartitionValueDto
                        {
                            Key = "ch",
                            Name = "Switzerland",
                            IsMaster = true,
                        },
                        new AppPartitionValueDto
                        {
                            Key = "de",
                            Name = "Germany",
                            Fallback = ["ch"],
                        },
                    ],
                },
            ],
        };

        var partitions_2 = await app.Apps.PutPartitionAsync("regional", updateRequest);
        var partition_2 = partitions_2.Items.Find(x => x.Key == "regional");

        Assert.Equal("Regional", partition_2?.Name);
        Assert.Equal(new[] { "language", "market" }, partition_2?.Dimensions.Select(x => x.Key).ToArray());

        await Verify(partitions_2);
    }

    [Fact]
    public async Task Should_not_update_partition_with_invalid_fallback()
    {
        // STEP 0: Create app.
        var (app, _) = await _.PostAppAsync();


        // STEP 1: Add partition.
        await AddPartitionAsync(app, "regional");


        // STEP 2: Update partition with a fallback to an unknown value.
        var updateRequest = new UpdateAppPartitionDto
        {
            Dimensions =
            [
                new AppPartitionDimensionDto
                {
                    Key = "market",
                    Values =
                    [
                        new AppPartitionValueDto
                        {
                            Key = "ch",
                            Fallback = ["xx"],
                        },
                    ],
                },
            ],
        };

        var ex = await Assert.ThrowsAnyAsync<SquidexException>(() =>
        {
            return app.Apps.PutPartitionAsync("regional", updateRequest);
        });

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Should_delete_partition()
    {
        // STEP 0: Create app.
        var (app, _) = await _.PostAppAsync();


        // STEP 1: Add partitions.
        await AddPartitionAsync(app, "regional");
        await AddPartitionAsync(app, "product");


        // STEP 2: Delete partition.
        var partitions_2 = await app.Apps.DeletePartitionAsync("regional");

        Assert.Equal(new[] { "product" }, partitions_2.Items.Select(x => x.Key).ToArray());

        await Verify(partitions_2);
    }

    private static async Task AddPartitionAsync(ISquidexClient app, string key)
    {
        var createRequest = new AddAppPartitionDto
        {
            Key = key,
        };

        await app.Apps.PostPartitionAsync(createRequest);
    }
}
