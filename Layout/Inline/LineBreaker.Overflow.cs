// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// What happens when a line became too wide.
internal sealed partial class LineBreaker
{
    private bool HandleOverflowIfNecessary()
    {
        if (_state is not LineState.Continue || Fits)
        {
            return false;
        }

        HandleOverflow();
        return true;
    }

    // Goes back to the last opportunity for a break that fits.
    private void HandleOverflow()
    {
        var parts = _line.Parts;
        var hyphenatedPart = _hyphenatedPart;
        RemoveHyphen();

        // How much the line has to become shorter
        var excess = _position - AvailableWidthToFit;
        var breakBefore = 0;
        var canBreakWords = _canBreakWords;
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            var part = parts[i];
            canBreakWords |= part.BreaksAnywhere;
            if (i < parts.Count - 1 && part.CanBreakAfter)
            {
                if (excess <= LayoutUnit.Zero)
                {
                    _position = AvailableWidthToFit + excess;
                    RewindAfterOverflow(i + 1);
                    return;
                }

                breakBefore = i + 1;
            }

            excess -= part.InlineSize;
            if (excess < LayoutUnit.Zero
                && part.Item.Kind is InlineItemKind.Text
                && part.Length > 0
                && part.CanBreakInside
                && BreakInside(i, -excess))
            {
                return;
            }

            if (excess < LayoutUnit.Zero && part.CanBreakInside && part.RubyColumn is { } column)
            {
                // The break after a later part is not possible anymore, because that part is not in
                // the line.
                breakBefore = 0;
                if (BreakInside(i, column))
                {
                    return;
                }
            }
        }

        // The first line has more room if its indentation disappears. This only counts if a
        // floating box is beside it.
        if (!_appliedIndent.IsZero && excess > LayoutUnit.Zero && _isFirstLine && _leadingFloats.Floats.Count > 0)
        {
            _position -= _appliedIndent;
            excess -= _appliedIndent;
            _appliedIndent = LayoutUnit.Zero;
            if (excess <= LayoutUnit.Zero)
            {
                _state = LineState.Done;
                return;
            }
        }

        if (_finder.Mode is WordBreakMode.Phrase && !_ignoresPhrases && _mode is LineBreakMode.Content)
        {
            _ignoresPhrases = true;
            StartAgain();
            return;
        }

        if (!_breaksWords && canBreakWords)
        {
            _breaksWords = true;
            StartAgain();
            return;
        }

        // Nothing fits, so the line is too wide. It ends at the first opportunity.
        _line.HasOverflow = true;
        AllowsScores = false;
        AllowsBalancing = false;
        if (hyphenatedPart is { } index && index < parts.Count)
        {
            _position += AddHyphen(index);
        }

        if (breakBefore > 0)
        {
            RewindAfterOverflow(breakBefore);
            return;
        }

        if (parts is [.., { RubyColumn.End: not null }])
        {
            // The rest of the column has to be in the next line, although this one did not become
            // shorter.
            _state = LineState.Done;
            return;
        }

        _state = CanBreakAfterLastPart
            ? LineState.Trailing
            : LineState.Overflow;
    }

    // Cuts the text of a part, so that it fits. Returns false if this is not possible.
    private bool BreakInside(int index, LayoutUnit availableWidth)
    {
        var part = _line.Parts[index];

        // The new width has to be smaller than before, or else this would never end.
        var smallerWidth = part.InlineSize - LayoutUnit.FromPixels(1);
        if (smallerWidth <= LayoutUnit.Zero)
        {
            if (!BreakAtPreviousOpportunity(part))
            {
                return false;
            }

            if (index + 1 < _line.Parts.Count)
            {
                RewindAfterOverflow(index + 1);
            }
            else
            {
                FinishAfterCut(part);
            }

            return true;
        }

        var savedStyle = _style;
        var savedPart = part.Clone();
        SetStyle(part.Item.Style);
        BreakText(part, part.Item, part.Item.Shape!, LayoutUnit.Min(availableWidth, smallerWidth), availableWidth);
        if (part.CanBreakAfter && part.InlineSize <= availableWidth && part.End < savedPart.End)
        {
            if (index + 1 < _line.Parts.Count)
            {
                _state = LineState.Trailing;
                Rewind(index + 1);
            }
            else
            {
                FinishAfterCut(part);
            }

            return true;
        }

        if (_hyphenatedPart is not null)
        {
            SubtractHyphen();
        }

        _line.Parts[index] = savedPart;
        SetStyle(savedStyle);
        return false;
    }

    // Ends the line within a ruby column. Everything after the column belongs to the next line,
    // even if the column does not become narrower.
    private bool BreakInside(int index, RubyColumn column)
    {
        var width = column.BaseLine.Width;
        Rewind(index);
        HandleRuby(width);
        var baseLine = _line.Parts[^1].RubyColumn!.BaseLine;
        var isShorter = baseLine.Width > LayoutUnit.Zero && baseLine.Width != width;
        if (!isShorter && (index > 0 || baseLine.Next is null))
        {
            return false;
        }

        _state = LineState.Done;
        return true;
    }

    // The last part became shorter. Spaces after it still belong to the line.
    private void FinishAfterCut(LinePart part)
    {
        _position = _line.ComputeWidth() + _clonedStartSize;
        _current = part.EndPosition;
        HandleTrailingSpaces(part.Item, part.Item.Shape!);
    }

    private void StartAgain()
    {
        AllowsScores = false;
        AllowsBalancing = false;
        _state = LineState.Continue;
        if (_line.Parts.Count > 0)
        {
            ApplyStyle(FindStyle(0));
            Rewind(0);
        }
        else
        {
            ApplyStyle(_style);
        }
    }

    // Ends the line before the part. Spaces after the break belong to the line, however.
    private void RewindAfterOverflow(int end)
    {
        var parts = _line.Parts;
        var openTagCount = 0;
        for (var i = end; i < parts.Count; i++)
        {
            var part = parts[i];
            var style = part.Item.Style;
            var kind = part.Item.Kind;
            if (kind is InlineItemKind.Text)
            {
                if (part.Length == 0)
                {
                    continue;
                }

                var hasHangingSpace = style.WrapsLines && !style.BreaksSpaces && IsSpace(_text[part.Start]);
                if (hasHangingSpace && (part.Shape is not null || (_canBreakWords && !_breaksWords)))
                {
                    if (part.Shape is not null && IsAllSpaces(part.Start + 1, part.End))
                    {
                        continue;
                    }

                    _state = LineState.Trailing;
                    Rewind(i);
                    return;
                }
            }
            else if (kind is InlineItemKind.Control && style.WrapsLines && !style.BreaksSpaces)
            {
                continue;
            }
            else if (kind is InlineItemKind.OpenTag)
            {
                if (openTagCount == 0)
                {
                    end = i;
                }

                openTagCount++;
                continue;
            }
            else if (kind is InlineItemKind.CloseTag)
            {
                if (openTagCount > 0)
                {
                    openTagCount--;
                }

                continue;
            }
            else if (kind is not InlineItemKind.Control && CanTrail(kind))
            {
                continue;
            }

            _state = LineState.Done;
            var firstRemovedPart = openTagCount > 0
                ? end
                : i;
            Rewind(firstRemovedPart);
            return;
        }

        if (openTagCount > 0)
        {
            _state = LineState.Done;
            Rewind(end);
            return;
        }

        _trailingSpace = TrailingSpaceState.Unknown;
        _position = _line.ComputeWidth() + _clonedStartSize;
        _state = LineState.Done;
        _line.IsLastLine |= IsAtEnd;
    }

    // Removes the parts from the given one on. The next line starts there.
    private void Rewind(int end)
    {
        var parts = _line.Parts;
        RewindFloats(end);
        var style = FindStyle(end);
        if (end > 0)
        {
            MoveAfter(parts[end - 1]);
            _trailingSpace = TrailingSpaceState.Unknown;
            parts.RemoveRange(end, parts.Count - end);
            while (!IsAtEnd && CurrentItem.Kind is InlineItemKind.Text && CurrentItem.Length == 0)
            {
                MoveAfter(CurrentItem);
            }
        }
        else
        {
            _current = _line.Start;
            if (parts is [{ RubyColumn: { } column }, ..])
            {
                _ruby = column.Start;
            }

            _trailingSpace = TrailingSpaceState.Leading;
            _mayHaveEndOverhang = false;
            parts.Clear();
        }

        SetStyle(style);
        _trailingSpacePart = null;
        if (_hyphenatedPart >= end)
        {
            _hyphenatedPart = null;
        }

        if (_hyphenatedPart is null && _hasHyphens)
        {
            RestoreHyphen();
        }

        // As in Chrome, the edges of an element that starts in this line count twice.
        _position = _line.ComputeWidth();
        if (_content.HasClonedEdges && _parent is null)
        {
            AddClonedEdges();
        }
    }

    private void RewindFloats(int end)
    {
        var parts = _line.Parts;
        for (var i = end; i < parts.Count; i++)
        {
            if (parts[i].ExclusionSpaceBeforeFloat is not { } exclusionSpace)
            {
                continue;
            }

            if (parts[i].Item.Index < _leadingFloats.EndItem)
            {
                // Count the boxes at the start again up to this one.
                _leadingFloatIndex = 0;
                for (var k = 0; k < i; k++)
                {
                    if (parts[k].Float is not null)
                    {
                        _leadingFloatIndex++;
                    }
                }
            }

            if (!ExclusionSpace.HasSameAreas(exclusionSpace))
            {
                ExclusionSpace = exclusionSpace;
                UpdateOpportunity();
            }

            return;
        }
    }

    // The style of the element before a part
    private ComputedStyle FindStyle(int index)
    {
        var parts = _line.Parts;
        if (parts[index].Item.Kind is InlineItemKind.Text or InlineItemKind.CloseTag)
        {
            return parts[index].Item.Style;
        }

        for (var i = index - 1; i >= 0; i--)
        {
            var item = parts[i].Item;
            if (item.Kind is InlineItemKind.Text or InlineItemKind.OpenTag)
            {
                return item.Style;
            }

            if (item.Kind is InlineItemKind.CloseTag)
            {
                return _content.GetOuterStyle(item);
            }
        }

        return _startStyle;
    }
}
