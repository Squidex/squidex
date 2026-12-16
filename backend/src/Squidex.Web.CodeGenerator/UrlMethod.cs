// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

#pragma warning disable SA1313 // Parameter names should begin with lower-case letter

namespace Squidex.Web.CodeGenerator;

// Only contains strings, so that the generator does not run again when nothing relevant has changed.
internal record struct UrlMethod(string ControllerName, string Signature, string Body);
