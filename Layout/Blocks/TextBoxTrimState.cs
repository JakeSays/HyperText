// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Blocks;

// Decides which lines of a block, or of the blocks inside, lose the space above or below their
// letters. The last line with content is only known at the end. If the end of the wrong line, or of
// none, was cut off, the layout of the block runs again with the right one.
// See https://drafts.csswg.org/css-inline-3/#propdef-text-box-trim.
internal struct TextBoxTrimState
{
    // Where the line starts that an earlier layout of the block found, or null
    private readonly InlinePosition? _knownLine;

    // The last child in the normal flow, or null if the property does not have an effect.
    private readonly LayoutNode? _lastChild;
    private TextBoxTrims _trims;

    // Where the last line with content starts, if the space below it is still there
    public InlinePosition? LastLine { get; private set; }

    public readonly bool IsActive => _trims is not TextBoxTrims.None;

    public readonly bool HasStart => _trims.HasFlag(TextBoxTrims.Start);

    // Whether the space at the end is still there.
    public readonly bool HasEnd => (_trims & (TextBoxTrims.End | TextBoxTrims.ColumnEnd)) is not TextBoxTrims.None;

    // Whether the last line in a column can still become less high, so that it fits.
    public readonly bool CanShortenColumn => _trims.HasFlag(TextBoxTrims.ColumnEnd) && _knownLine is null;

    public TextBoxTrimState(LayoutBlock block, BoxFragmentBuilder builder, bool isResuming, InlinePosition? knownLine = null)
    {
        _knownLine = knownLine;
        _trims = FindTrims(block, builder, isResuming);
        if (IsActive)
        {
            _lastChild = block.Children.FindLast(static child => child is LayoutBox { IsFloatingOrAbsolute: false });
        }
    }

    // The layout of columns starts here too, because the property also has an effect on everything
    // in them.
    public static TextBoxTrims FindTrims(LayoutBlock block, BoxFragmentBuilder builder, bool isResuming)
    {
        // The other values are for lines, or for blocks in the same formatting context. The layout
        // of the block sets them again.
        const TextBoxTrims InheritedTrims = TextBoxTrims.Start | TextBoxTrims.End | TextBoxTrims.ColumnStart | TextBoxTrims.ColumnEnd;
        var space = builder.Space;
        var trims = space.TextBoxTrims & InheritedTrims;
        if (!builder.Edges.BlockStart.IsZero)
        {
            trims &= ~TextBoxTrims.Start;
        }

        if (!builder.Edges.BlockEnd.IsZero)
        {
            trims &= ~TextBoxTrims.End;
        }

        var style = block.ContentStyle;
        var ownTrims = style.TextBoxTrims;
        if (ownTrims is TextBoxTrims.None)
        {
            return trims;
        }

        if (!space.IsAnonymous)
        {
            trims |= ownTrims;
        }

        const TextBoxTrims ColumnTrims = TextBoxTrims.ColumnStart | TextBoxTrims.ColumnEnd;
        if (space.Fragmentainer is not { Kind: FragmentainerKind.Column })
        {
            // The letters must not be outside of the page.
            return trims & ~ColumnTrims;
        }

        if (!isResuming)
        {
            trims &= ~TextBoxTrims.ColumnStart;
        }
        else if (trims.HasFlag(TextBoxTrims.Start))
        {
            trims |= TextBoxTrims.ColumnStart;
        }

        if (trims.HasFlag(TextBoxTrims.End))
        {
            trims |= TextBoxTrims.ColumnEnd;
        }

        // The breaks between the columns around the block do not count for the property of the
        // block itself.
        if (!space.IsAnonymous && style.Border.BoxDecorationBreak is not CssValueKeyword.Clone)
        {
            if (ownTrims.HasFlag(TextBoxTrims.Start))
            {
                trims &= ~TextBoxTrims.ColumnStart;
            }

            if (ownTrims.HasFlag(TextBoxTrims.End))
            {
                trims &= ~TextBoxTrims.ColumnEnd;
            }
        }

        return trims;
    }

    // The part of the state that matters for a child. The last argument is true if more content
    // certainly follows after the child.
    public static TextBoxTrims CreateForChild(TextBoxTrims trims, bool hasSuccessor)
    {
        return hasSuccessor
            ? trims & ~TextBoxTrims.End
            : trims;
    }

    public readonly TextBoxTrims CreateForBlock(LayoutBox child)
    {
        return CreateForChild(_trims, child != _lastChild);
    }

    public readonly TextBoxTrims CreateForLine(LineContinuation? start)
    {
        return HasEnd && _knownLine == GetPosition(start)
            ? _trims | TextBoxTrims.LineEnd
            : _trims;
    }

    public void Update(LayoutBox child)
    {
        _trims &= ~(TextBoxTrims.Start | TextBoxTrims.ColumnStart);
        if (_trims.HasFlag(TextBoxTrims.End) && child == _lastChild)
        {
            ClearEnd();
        }
    }

    public void Update(LineLayoutContext context, LayoutResult line)
    {
        _trims &= ~TextBoxTrims.ColumnStart;
        if (context.Next is not { IsPastFirstLine: false })
        {
            _trims &= ~TextBoxTrims.Start;
        }

        if (!_trims.HasFlag(TextBoxTrims.End))
        {
            return;
        }

        if (line.EndTrim is not null)
        {
            ClearEnd();
        }
        else if (!line.IsSelfCollapsing && _knownLine is null)
        {
            LastLine = GetPosition(context.Start);
        }
    }

    // The line does not fit into the column, but maybe it does as soon as the space below its
    // letters is gone.
    public void KeepLastLine(LineLayoutContext context)
    {
        LastLine = GetPosition(context.Start);
    }

    public void ClearEnd()
    {
        _trims &= ~(TextBoxTrims.End | TextBoxTrims.ColumnEnd);
    }

    private static InlinePosition GetPosition(LineContinuation? start)
    {
        return start?.Position ?? default;
    }
}
