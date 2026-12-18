// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure.Queries;
using Squidex.Providers.MySql;
using Squidex.Providers.Postgres;
using Squidex.Providers.SqlServer;

namespace Squidex.EntityFramework.Infrastructure.Queries;

public class SqlDialectTests
{
    [Theory]
    [InlineData("x\" OR 1=1 --", "\"x\"\" OR 1=1 --\"")]
    [InlineData("x->y OR 1=1", "\"x->y OR 1=1\"")]
    public void Should_escape_field_for_postgres(string field, string expected)
    {
        Assert.StartsWith(expected, OrderBy(PostgresDialect.Instance, field), StringComparison.Ordinal);
    }

    [Fact]
    public void Should_escape_field_for_mysql()
    {
        Assert.StartsWith("`x`` OR 1=1 --`", OrderBy(MySqlDialect.Instance, "x` OR 1=1 --"), StringComparison.Ordinal);
    }

    [Fact]
    public void Should_escape_field_for_sql_server()
    {
        Assert.StartsWith("[x]] OR 1=1 --]", OrderBy(SqlServerDialect.Instance, "x] OR 1=1 --"), StringComparison.Ordinal);
    }

    private static string OrderBy(SqlDialect dialect, string field)
    {
        return dialect.OrderBy(new PropertyPath([field]), SortOrder.Ascending, false);
    }
}
