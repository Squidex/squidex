// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

namespace Squidex.Domain.Apps.Core;

public ref struct PartitionKeyEnumerator(string? text)
{
    private ReadOnlySpan<char> remaining = text;
    private bool hasRemaining = text != null;

    public PartitionKeyDimension Current { get; private set; }

    public bool MoveNext()
    {
        if (!hasRemaining)
        {
            return false;
        }

        var part = remaining;

        var partEnd = remaining.IndexOf(PartitionKey.PartSeparator);
        if (partEnd >= 0)
        {
            part = remaining[..partEnd];
            remaining = remaining[(partEnd + 1)..];
        }
        else
        {
            hasRemaining = false;
        }

        // Parts without separator have no name, so that they can be detected as invalid.
        var separator = part.IndexOf(PartitionKey.ValueSeparator);
        if (separator >= 0)
        {
            Current = new PartitionKeyDimension(part[..separator], part[(separator + 1)..]);
        }
        else
        {
            Current = new PartitionKeyDimension(default, part);
        }

        return true;
    }
}
