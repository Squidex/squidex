// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Infrastructure;
using Squidex.Infrastructure.Caching;

namespace Squidex.Domain.Apps.Entities.Contents.GraphQL.Cache;

internal sealed class ScopedQueryCache<T>(IQueryCache<DomainId, T> inner, DomainId scope) : IQueryCache<DomainId, T>
{
    public void Set(DomainId key, T item, TimeSpan cacheDuration)
    {
        inner.Set(DomainId.Combine(scope, key), item, cacheDuration);
    }

    public bool TryGet(DomainId key, out T result)
    {
        return inner.TryGet(DomainId.Combine(scope, key), out result);
    }
}
