// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Dom;

namespace HyperText.Layout.Positions;

// Connects the characters of a block in the layout with their origin in the document.
internal sealed class TextMap
{
    // In the order of the text, which is also that of the document
    public ImmutableArray<TextMapUnit> Units { get; }

    public TextMap(ImmutableArray<TextMapUnit> units)
    {
        Units = units;
    }

    // The origin of a place between two characters. If something else is between them in the
    // document, the preference decides. The result is null if the characters beside the place are
    // not in the document.
    public DomPosition? FindPosition(int textOffset, bool prefersPrevious)
    {
        TextMapUnit? found = null;
        for (var i = FindFirstUnit(textOffset); i < Units.Length && Units[i].TextStart <= textOffset; i++)
        {
            found = Units[i];
            if (prefersPrevious)
            {
                break;
            }
        }

        if (found is not { } unit)
        {
            return null;
        }

        var offset = unit.Kind is TextMapKind.Collapsed && !prefersPrevious
            ? unit.NodeEnd
            : unit.GetNodeOffset(textOffset);
        return CreatePosition(unit.Node, offset);
    }

    // The place of a position in the layout. The units are those of the node with the position. The
    // offset in an element is that of an imaginary character.
    public int FindTextOffset(int firstUnit, int unitCount, int nodeOffset)
    {
        for (var i = firstUnit; i < firstUnit + unitCount; i++)
        {
            var unit = Units[i];
            if (nodeOffset < unit.NodeEnd)
            {
                return nodeOffset < unit.NodeStart
                    ? unit.TextStart
                    : unit.GetTextOffset(nodeOffset);
            }
        }

        return Units[firstUnit + unitCount - 1].TextEnd;
    }

    // The first unit that ends at or after the place
    private int FindFirstUnit(int textOffset)
    {
        var low = 0;
        var high = Units.Length;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (Units[middle].TextEnd < textOffset)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    // An element itself cannot contain the position, but its parent can.
    private static DomPosition? CreatePosition(Node node, int offset)
    {
        if (node is CharacterData)
        {
            return new DomPosition(node, offset);
        }

        if (node.Parent is null)
        {
            return null;
        }

        return offset == 0
            ? DomPosition.GetBefore(node)
            : DomPosition.GetAfter(node);
    }
}
