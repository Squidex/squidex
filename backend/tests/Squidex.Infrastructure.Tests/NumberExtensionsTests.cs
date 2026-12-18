// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Globalization;

namespace Squidex.Infrastructure;

public class NumberExtensionsTests
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(42, "42")]
    [InlineData(12.5, "12.5")]
    [InlineData(19.99, "19.99")]
    [InlineData(-0.1, "-0.1")]
    [InlineData(0.1 + 0.2, "0.3")]
    [InlineData(1e-10, "0.0000000001")]
    [InlineData(1e15, "1000000000000000")]
    public void Should_convert_to_rounded_decimal(double source, string expected)
    {
        var actual = source.ToRoundedDecimal();

        Assert.Equal(expected, actual.ToString(CultureInfo.InvariantCulture));
    }
}
