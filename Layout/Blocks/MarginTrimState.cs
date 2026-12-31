// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Blocks;

// Removes the margins of the content at the start and at the end of a block, because of the
// property "margin-trim". Nobody knows in advance which child is the last one that is not empty. So
// if there are margins after it, the block starts over.
internal struct MarginTrimState
{
    private readonly bool _trimsStart;
    private readonly bool _trimsEnd;

    // The margins before the block, which stay as they are
    private MarginStrut _outerMargins;

    // The last child that is not empty, or null for a line. All margins after it are at the end of
    // the block.
    private LayoutBox? _lastChild;
    private bool _hasLastChild;

    // Whether this layout starts over, so that the last child is known from the beginning.
    private bool _isRepeated;

    // Whether the last child is finished, so that all other margins disappear.
    public bool IsAtEnd { get; private set; }

    public readonly bool IsActive => _trimsStart || _trimsEnd;

    public MarginTrimState(ComputedStyle style)
    {
        _trimsStart = style.TrimsStartMargins;
        _trimsEnd = style.TrimsEndMargins;
    }

    // Prepares the next layout after one that found margins at the end.
    public readonly MarginTrimState Repeat()
    {
        var state = this;
        state._isRepeated = true;
        state.IsAtEnd = !_hasLastChild;
        return state;
    }

    // Prepares the next layout after one that ended for another reason.
    public readonly MarginTrimState Restart()
    {
        return _isRepeated
            ? Repeat()
            : this;
    }

    public MarginStrut Start(MarginStrut margins)
    {
        _outerMargins = margins;
        margins.TrimsMargins |= _trimsStart;
        return margins;
    }

    // Whether margins at the end of a child are at the end of this block as well. The child is null
    // for a line.
    public readonly bool ContainsEnd(LayoutBox? child)
    {
        return _isRepeated && (IsAtEnd || child == _lastChild);
    }

    // Finds the margins after a child.
    public MarginStrut Update(LayoutBox? child, bool isSelfCollapsing, MarginStrut margins)
    {
        if (!_isRepeated)
        {
            if (!isSelfCollapsing)
            {
                _lastChild = child;
                _hasLastChild = true;
            }

            return margins;
        }

        // An empty line can precede a block in an inline element.
        if (!IsAtEnd && (child != _lastChild || isSelfCollapsing))
        {
            return margins;
        }

        IsAtEnd = true;
        return default;
    }

    // Finds the margins that leave the block at its end. The result is false if the layout has to
    // start over. An ancestor can also demand that there are none.
    public readonly bool Finish(ref MarginStrut margins)
    {
        if (!IsActive)
        {
            return true;
        }

        if (_trimsEnd && !_isRepeated && !margins.IsEmpty)
        {
            return false;
        }

        // The margins before an empty block go through it.
        if (!_hasLastChild)
        {
            margins = _outerMargins;
        }
        else if (_trimsEnd)
        {
            margins = default;
        }

        return true;
    }

    // Whether the layout has to start over because margins would leave the block at the end of an
    // ancestor.
    public readonly bool HasUnexpectedMargins(MarginStrut margins)
    {
        return !_isRepeated && !margins.IsEmpty;
    }
}
