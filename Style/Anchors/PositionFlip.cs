// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;

namespace HyperText.Style.Anchors;

// Another version of a position: mirrored across the lines, along them, or with both directions
// exchanged. Every series of these changes has the same effect as some of them in this order.
internal readonly struct PositionFlip : IEquatable<PositionFlip>
{
    private static readonly ImmutableArray<CssLogicalSide> Sides =
    [
        CssLogicalSide.InlineStart,
        CssLogicalSide.InlineEnd,
        CssLogicalSide.BlockStart,
        CssLogicalSide.BlockEnd,
    ];

    // The properties are in the order of the sides.
    private static readonly ImmutableArray<CssPropertyId> Insets =
    [
        CssPropertyId.InsetInlineStart,
        CssPropertyId.InsetInlineEnd,
        CssPropertyId.InsetBlockStart,
        CssPropertyId.InsetBlockEnd,
    ];

    private static readonly ImmutableArray<CssPropertyId> Margins =
    [
        CssPropertyId.MarginInlineStart,
        CssPropertyId.MarginInlineEnd,
        CssPropertyId.MarginBlockStart,
        CssPropertyId.MarginBlockEnd,
    ];

    // Each property is next to the one for the other direction.
    private static readonly ImmutableArray<CssPropertyId> Sizes =
    [
        CssPropertyId.BlockSize,
        CssPropertyId.InlineSize,
        CssPropertyId.MinBlockSize,
        CssPropertyId.MinInlineSize,
        CssPropertyId.MaxBlockSize,
        CssPropertyId.MaxInlineSize,
    ];

    public bool IsBlockMirrored { get; }

    public bool IsInlineMirrored { get; }

    // Whether the direction along the lines and that across them are exchanged.
    public bool IsTurned { get; }

    public bool IsNone => !IsBlockMirrored && !IsInlineMirrored && !IsTurned;

    private PositionFlip(bool isBlockMirrored, bool isInlineMirrored, bool isTurned)
    {
        IsBlockMirrored = isBlockMirrored;
        IsInlineMirrored = isInlineMirrored;
        IsTurned = isTurned;
    }

    // Adds a change after all others. The words "flip-x" and "flip-y" depend on the direction of
    // the lines.
    public PositionFlip Add(CssValueKeyword change, bool isHorizontal)
    {
        return change switch
        {
            CssValueKeyword.FlipBlock => Mirror(true),
            CssValueKeyword.FlipInline => Mirror(false),
            CssValueKeyword.FlipStart => new PositionFlip(IsBlockMirrored, IsInlineMirrored, !IsTurned),
            CssValueKeyword.FlipX => Mirror(!isHorizontal),
            CssValueKeyword.FlipY => Mirror(isHorizontal),
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "The change is not defined."),
        };
    }

    // The side whose value is at the other side after the change
    public CssLogicalSide FindSource(CssLogicalSide side)
    {
        var index = Sides.IndexOf(side);
        var isBlock = side is CssLogicalSide.BlockStart or CssLogicalSide.BlockEnd;
        var isMirrored = isBlock
            ? IsBlockMirrored
            : IsInlineMirrored;
        if (isMirrored)
        {
            // The sides of a direction are beside each other.
            index ^= 1;
        }

        if (IsTurned)
        {
            const int DirectionBit = 2;
            index ^= DirectionBit;
        }

        return Sides[index];
    }

    // Declarations that get their values from other properties. The first position still contains
    // the values.
    public ImmutableArray<CssDeclaration> CreateDeclarations()
    {
        var declarations = ImmutableArray.CreateBuilder<CssDeclaration>();
        var inverse = Invert();
        for (var i = 0; i < Sides.Length; i++)
        {
            var source = Sides.IndexOf(inverse.FindSource(Sides[i]));
            if (source != i)
            {
                AddDeclaration(Insets[i], Insets[source]);
                AddDeclaration(Margins[i], Margins[source]);
            }
        }

        // Even if these properties stay the same, their values can become others.
        var alignSource = IsTurned
            ? CssPropertyId.JustifySelf
            : CssPropertyId.AlignSelf;
        AddDeclaration(CssPropertyId.AlignSelf, alignSource);
        var justifySource = IsTurned
            ? CssPropertyId.AlignSelf
            : CssPropertyId.JustifySelf;
        AddDeclaration(CssPropertyId.JustifySelf, justifySource);
        AddDeclaration(CssPropertyId.PositionArea, CssPropertyId.PositionArea);
        if (IsTurned)
        {
            for (var i = 0; i < Sizes.Length; i++)
            {
                AddDeclaration(Sizes[i], Sizes[i ^ 1]);
            }
        }

        return declarations.DrainToImmutable();

        void AddDeclaration(CssPropertyId property, CssPropertyId source)
        {
            declarations.Add(new CssDeclaration(property, new FlippedValue(source), false));
        }
    }

    public bool Equals(PositionFlip other)
    {
        return IsBlockMirrored == other.IsBlockMirrored && IsInlineMirrored == other.IsInlineMirrored && IsTurned == other.IsTurned;
    }

    public override bool Equals(object? obj)
    {
        return obj is PositionFlip other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(IsBlockMirrored, IsInlineMirrored, IsTurned);
    }

    public static bool operator ==(PositionFlip left, PositionFlip right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PositionFlip left, PositionFlip right)
    {
        return !left.Equals(right);
    }

    // The change that leads back to the first position
    private PositionFlip Invert()
    {
        return IsTurned
            ? new PositionFlip(IsInlineMirrored, IsBlockMirrored, true)
            : this;
    }

    // If both directions were exchanged before, this affects the other one of them at the start.
    private PositionFlip Mirror(bool isBlock)
    {
        return isBlock != IsTurned
            ? new PositionFlip(!IsBlockMirrored, IsInlineMirrored, IsTurned)
            : new PositionFlip(IsBlockMirrored, !IsInlineMirrored, IsTurned);
    }
}
