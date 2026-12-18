// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.OData.Edm;

namespace Squidex.Infrastructure.Queries.OData;

public sealed class EdmAliasProperty(IEdmStructuredType declaringType, string name, IEdmTypeReference type, string path)
    : EdmStructuralProperty(declaringType, name, type)
{
    public string Path => path;
}
