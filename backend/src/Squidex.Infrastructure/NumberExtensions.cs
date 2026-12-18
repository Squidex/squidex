// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Globalization;

namespace Squidex.Infrastructure;

public static class NumberExtensions
{
    public static decimal ToRoundedDecimal(this double value)
    {
        // Since .NET 11 a cast returns the exact binary value, e.g. 19.989999999999998436805981328 for 19.99.
        return decimal.Parse(value.ToString("G15", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
