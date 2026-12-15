// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Domain.Apps.Core.TestHelpers;
using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Domain.Apps.Entities.TestHelpers;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Collections;
using Squidex.Infrastructure.Validation;

namespace Squidex.Domain.Apps.Entities.Apps.DomainObject.Guards;

public class GuardAppPartitionsTests : IClassFixture<TranslationsFixture>
{
    private readonly IAppProvider appProvider = A.Fake<IAppProvider>();
    private readonly App app = new App { Partitions = AppPartitions.Empty.Add("regional") };

    [Fact]
    public void CanAdd_should_throw_exception_if_key_is_null()
    {
        var command = new AddAppPartition();

        ValidationAssert.Throws(() => GuardAppPartitions.CanAdd(command, app),
            new ValidationError("PartitionKey is required.", "PartitionKey"));
    }

    [Fact]
    public void CanAdd_should_throw_exception_if_key_is_not_valid()
    {
        var command = new AddAppPartition { PartitionKey = "invalid key" };

        ValidationAssert.Throws(() => GuardAppPartitions.CanAdd(command, app),
            new ValidationError("PartitionKey is not a valid value.", "PartitionKey"));
    }

    [Fact]
    public void CanAdd_should_throw_exception_if_key_is_reserved()
    {
        var command = new AddAppPartition { PartitionKey = "language" };

        ValidationAssert.Throws(() => GuardAppPartitions.CanAdd(command, app),
            new ValidationError("Key 'language' is reserved.", "PartitionKey"));
    }

    [Fact]
    public void CanAdd_should_throw_exception_if_key_already_exists()
    {
        var command = new AddAppPartition { PartitionKey = "Regional" };

        ValidationAssert.Throws(() => GuardAppPartitions.CanAdd(command, app),
            new ValidationError("Key 'Regional' has been added twice.", "PartitionKey"));
    }

    [Fact]
    public void CanAdd_should_not_throw_exception_if_command_is_valid()
    {
        var command = new AddAppPartition { PartitionKey = "product", Name = "Product" };

        GuardAppPartitions.CanAdd(command, app);
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_partition_not_found()
    {
        var command = CreateUpdate("unknown", Language(), Market());

        Assert.Throws<DomainObjectNotFoundException>(() => GuardAppPartitions.CanUpdate(command, app));
    }

    [Fact]
    public void CanUpdate_should_not_throw_exception_if_no_dimension_is_language()
    {
        var command = CreateUpdate("regional", Market());

        GuardAppPartitions.CanUpdate(command, app);
    }

    [Fact]
    public void CanUpdate_should_not_throw_exception_if_dimensions_are_not_defined()
    {
        var command = new UpdateAppPartition { PartitionKey = "regional", Name = "Regional" };

        GuardAppPartitions.CanUpdate(command, app);
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_fallback_is_value_itself()
    {
        var command = CreateUpdate("regional", Language(), MarketWithFallback("ch", "ch"));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("Value cannot fall back to itself.", "Dimensions[1].Values[0].Fallback"));
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_fallback_not_found()
    {
        var command = CreateUpdate("regional", Language(), MarketWithFallback("ch", "us"));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("Dimension does not have fallback value 'us'.", "Dimensions[1].Values[0].Fallback"));
    }

    [Fact]
    public void CanUpdate_should_not_throw_exception_if_fallback_is_valid()
    {
        var command = CreateUpdate("regional", Language(), MarketWithFallback("ch", "de"));

        GuardAppPartitions.CanUpdate(command, app);
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_dimension_has_two_master_values()
    {
        var values = ReadonlyList.Create(new AppPartitionValue("ch", IsMaster: true), new AppPartitionValue("de", IsMaster: true));

        var command = CreateUpdate("regional", Language(), new AppPartitionDimension("market", Values: values));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("A dimension can only have one master value.", "Dimensions[1].Values[1].IsMaster"));
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_master_value_has_fallbacks()
    {
        var values = ReadonlyList.Create(new AppPartitionValue("ch", Fallback: ReadonlyList.Create("de"), IsMaster: true), new AppPartitionValue("de"));

        var command = CreateUpdate("regional", Language(), new AppPartitionDimension("market", Values: values));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("The master value cannot have fallback values.", "Dimensions[1].Values[0].Fallback"));
    }

    [Fact]
    public void CanUpdate_should_not_throw_exception_if_dimension_has_master_value()
    {
        var values = ReadonlyList.Create(new AppPartitionValue("ch", IsMaster: true), new AppPartitionValue("de", Fallback: ReadonlyList.Create("ch")));

        var command = CreateUpdate("regional", Language(), new AppPartitionDimension("market", Values: values));

        GuardAppPartitions.CanUpdate(command, app);
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_two_dimensions_are_language()
    {
        var command = CreateUpdate("regional", Language(), Language("locale"));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("Only one dimension can be the language.", "Dimensions"));
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_dimension_key_is_used_twice()
    {
        var command = CreateUpdate("regional", Language(), Market(), Market());

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("Key 'market' has been added twice.", "Dimensions[2].Key"));
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_dimension_has_no_values()
    {
        var command = CreateUpdate("regional", Language(), new AppPartitionDimension("market"));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("Values is required.", "Dimensions[1].Values"));
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_value_key_is_not_valid()
    {
        var command = CreateUpdate("regional", Language(), Market("ch", "invalid value"));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("Key is not a valid value.", "Dimensions[1].Values[1].Key"));
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_value_key_is_used_twice()
    {
        var command = CreateUpdate("regional", Language(), Market("ch", "CH"));

        ValidationAssert.Throws(() => GuardAppPartitions.CanUpdate(command, app),
            new ValidationError("Key 'CH' has been added twice.", "Dimensions[1].Values[1].Key"));
    }

    [Fact]
    public void CanUpdate_should_not_throw_exception_if_partition_is_valid()
    {
        var command = CreateUpdate("regional", Language(), Market());

        GuardAppPartitions.CanUpdate(command, app);
    }

    [Fact]
    public void CanUpdate_should_throw_exception_if_key_has_other_casing()
    {
        var command = new UpdateAppPartition { PartitionKey = "Regional" };

        Assert.Throws<DomainObjectNotFoundException>(() => GuardAppPartitions.CanUpdate(command, app));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("Regional")]
    public async Task CanDelete_should_throw_exception_if_partition_not_found(string key)
    {
        var command = new DeleteAppPartition { PartitionKey = key };

        await Assert.ThrowsAsync<DomainObjectNotFoundException>(() => GuardAppPartitions.CanDelete(command, app, appProvider, default));
    }

    [Fact]
    public async Task CanDelete_should_throw_exception_if_partition_is_used()
    {
        SetupSchemas(
            new Schema { Name = "schema1" }.AddString(1, "field", Partitioning.FromString("regional")),
            new Schema { Name = "schema2" }.AddString(1, "field", Partitioning.Language),
            new Schema { Name = "schema3" }.AddString(1, "field", Partitioning.FromString("Regional")));

        var command = new DeleteAppPartition { PartitionKey = "regional" };

        await ValidationAssert.ThrowsAsync(() => GuardAppPartitions.CanDelete(command, app, appProvider, default),
            new ValidationError("Partition is used by schema 'schema1'.", "PartitionKey"),
            new ValidationError("Partition is used by schema 'schema3'.", "PartitionKey"));
    }

    [Fact]
    public async Task CanDelete_should_not_throw_exception_if_partition_is_not_used()
    {
        SetupSchemas(new Schema { Name = "schema1" }.AddString(1, "field", Partitioning.Language));

        var command = new DeleteAppPartition { PartitionKey = "regional" };

        await GuardAppPartitions.CanDelete(command, app, appProvider, default);
    }

    private void SetupSchemas(params Schema[] schemas)
    {
        A.CallTo(() => appProvider.GetSchemasAsync(app.Id, default))
            .Returns(schemas.ToList());
    }

    private static UpdateAppPartition CreateUpdate(string key, params AppPartitionDimension[] dimensions)
    {
        return new UpdateAppPartition { PartitionKey = key, Dimensions = ReadonlyList.Create(dimensions) };
    }

    private static AppPartitionDimension Language(string key = "language")
    {
        return new AppPartitionDimension(key, IsLanguage: true);
    }

    private static AppPartitionDimension MarketWithFallback(string value, string fallback)
    {
        var values = ReadonlyList.Create(new AppPartitionValue(value, Fallback: ReadonlyList.Create(fallback)), new AppPartitionValue("de"));

        return new AppPartitionDimension("market", Values: values);
    }

    private static AppPartitionDimension Market(params string[] values)
    {
        var keys = values.Length > 0 ? values : ["ch", "de"];

        return new AppPartitionDimension("market", "Market", Values: keys.Select(x => new AppPartitionValue(x)).ToReadonlyList());
    }
}
