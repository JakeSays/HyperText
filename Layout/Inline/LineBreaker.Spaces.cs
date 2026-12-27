// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;

namespace Std.Html.Layout.Inline;

// The spaces at the end of a line.
internal sealed partial class LineBreaker
{
    private void HandleTrailingSpaces(InlineItem item, ShapedText shape)
    {
        if (!_wraps)
        {
            _state = LineState.Done;
            return;
        }

        var style = item.Style;
        var position = _current.Text;
        if (style.CollapsesSpaces && !IsOtherSpace(_text[position]))
        {
            if (_text[position] != ' ')
            {
                if (position > 0 && IsSpace(_text[position - 1]))
                {
                    _trailingSpace = TrailingSpaceState.Collapsible;
                }

                _state = LineState.Done;
                return;
            }

            // The text contains only one space after another collapsed.
            position++;
            if (_trailingSpace is not TrailingSpaceState.Preserved)
            {
                _trailingSpace = TrailingSpaceState.Collapsed;
            }

            _line.Parts[^1].CanBreakAfter = true;
        }
        else if (!style.BreaksSpaces)
        {
            var end = position;
            while (end < item.End && (IsSpace(_text[end]) || IsOtherSpace(_text[end])))
            {
                end++;
            }

            if (end == position)
            {
                if (end > 0 && (IsSpace(_text[end - 1]) || IsOtherSpace(_text[end - 1])))
                {
                    _trailingSpace = TrailingSpaceState.Preserved;
                }

                _state = LineState.Done;
                return;
            }

            var part = AddItem(item, end);
            part.CreatesLine = true;
            part.HasOnlyHangingSpaces = true;
            part.HasOnlyDirectionlessSpaces = true;
            part.Shape = shape.Slice(part.Start, part.End);
            part.InlineSize = _mode is LineBreakMode.MinimumSize
                ? LayoutUnit.Zero
                : part.Shape.SnappedWidth;
            _position += part.InlineSize;
            part.CanBreakAfter = end < _text.Length && !IsSpace(_text[end]) && !IsOtherSpace(_text[end]);
            position = end;
            _trailingSpace = TrailingSpaceState.Preserved;
        }

        _current = new InlinePosition(_current.Item, position);
        if (position < item.End)
        {
            _state = LineState.Done;
            return;
        }

        if (_line.Parts.Count == 0 || _line.Parts[^1].Item != item)
        {
            HandleEmptyText(item);
        }
        else
        {
            MoveAfter(item);
        }

        _state = LineState.Trailing;
    }

    private void RemoveTrailingSpace()
    {
        if (!_hasForcedBreak)
        {
            RewindTrailingOpenTags();
        }

        FindTrailingSpace();
        if (_trailingSpacePart is not { } part)
        {
            return;
        }

        var wasSaturated = _position == LayoutUnit.Maximum;
        _position -= part.InlineSize;
        if (_shapeWithoutSpace is { } shape)
        {
            part.End--;
            part.Shape = shape;
            part.InlineSize = shape.SnappedWidth;
            _position += part.InlineSize;
        }
        else
        {
            part.End = part.Start;
            part.Shape = null;
            part.InlineSize = LayoutUnit.Zero;
        }

        if (wasSaturated)
        {
            _position = _line.ComputeWidth();
        }

        _trailingSpacePart = null;
        _trailingSpace = TrailingSpaceState.Collapsed;
    }

    // Start tags at the end of a line belong to the next one.
    private void RewindTrailingOpenTags()
    {
        var parts = _line.Parts;
        var end = parts.Count;
        while (end > 0 && parts[end - 1].Item.Kind is InlineItemKind.OpenTag)
        {
            end--;
        }

        if (end > 0 && end < parts.Count)
        {
            var position = parts[end].StartPosition;
            Rewind(end);
            _current = position;
        }
    }

    private LayoutUnit FindTrailingSpaceWidth()
    {
        FindTrailingSpace();
        if (_trailingSpacePart is null)
        {
            return LayoutUnit.Zero;
        }

        return _shapeWithoutSpace is null
            ? _trailingSpacePart.InlineSize
            : _trailingSpacePart.InlineSize - _shapeWithoutSpace.SnappedWidth;
    }

    private void FindTrailingSpace()
    {
        if (_trailingSpace is not TrailingSpaceState.Unknown and not TrailingSpaceState.Collapsible)
        {
            _trailingSpacePart = null;
            return;
        }

        _trailingSpace = TrailingSpaceState.None;
        var parts = _line.Parts;
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            var part = parts[i];
            if (part.Item.EndCollapse is SpaceCollapse.Opaque
                || (part.Item.Kind is InlineItemKind.Text && part.Length == 0)
                || part.Item.IsForcedBreak)
            {
                continue;
            }

            if (part.Item.Kind is InlineItemKind.Control)
            {
                _trailingSpace = TrailingSpaceState.Preserved;
            }
            else if (part.Item.Kind is InlineItemKind.Text)
            {
                var last = _text[part.End - 1];
                if (IsOtherSpace(last) || (IsSpace(last) && part.Item.Style.PreservesSpaces))
                {
                    _trailingSpace = TrailingSpaceState.Preserved;
                }
                else if (IsSpace(last) && part.Shape is not null)
                {
                    if (_trailingSpacePart != part)
                    {
                        _trailingSpacePart = part;
                        _shapeWithoutSpace = part.Length > 1
                            ? ShapeEnd(part, part.End - 1)
                            : null;
                    }

                    _trailingSpace = TrailingSpaceState.Collapsible;
                    return;
                }
            }

            break;
        }

        _trailingSpacePart = null;
    }

    // The glyphs of a part without its end. The last letters can look different after that.
    private ShapedText ShapeEnd(LinePart part, int end)
    {
        var shape = part.Shape!;
        var lastSafe = NeedsExactEnd(part.Item)
            ? shape.FindPreviousSafeBreak(end)
            : end;
        if (lastSafe == end || lastSafe <= part.Start)
        {
            return shape.Slice(part.Start, end);
        }

        var last = _content.Fonts.Shape(_text, lastSafe, end, part.Item.Style, part.Item.IsRightToLeft);
        return ShapedText.Join(shape.Slice(part.Start, lastSafe), LetterSpacing.Create(part.Item.Style).Apply(last, _text, false));
    }

    // Spaces at the end of a line have the direction of the paragraph, even if they are in a text with another direction.
    private void SplitTrailingSpaces()
    {
        if (_trailingSpace is TrailingSpaceState.Leading or TrailingSpaceState.None
            || !_content.NeedsBidi
            || _mode is LineBreakMode.MinimumSize)
        {
            return;
        }

        var parts = _line.Parts;
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            var part = parts[i];
            if (part.HasOnlyDirectionlessSpaces || part.Item.EndCollapse is SpaceCollapse.Opaque || part.Item.IsForcedBreak)
            {
                continue;
            }

            if (part.Item.Kind is not InlineItemKind.Text and not InlineItemKind.Control)
            {
                return;
            }

            var end = part.End;
            while (end > part.Start && (IsSpace(_text[end - 1]) || BidiClasses.Find(_text[end - 1]) is BidiClass.WhiteSpace))
            {
                end--;
            }

            if (end == part.Start)
            {
                part.HasOnlyDirectionlessSpaces = true;
                continue;
            }

            var hasBaseLevel = part.Item.BidiLevel == _line.BaseBidiLevel;
            if (end < part.End && !hasBaseLevel && part.Shape is { } shape)
            {
                var size = part.InlineSize;
                var spaces = new LinePart(part.Item, end, part.End, part.BreaksAnywhere, part.CreatesLine, part.HasWaitingFloats)
                {
                    HasOnlyDirectionlessSpaces = true,
                    Shape = shape.Slice(end, part.End),
                };
                part.Shape = shape.Slice(part.Start, end);
                part.End = end;
                part.InlineSize = part.Shape.SnappedWidth;
                spaces.InlineSize = size - part.InlineSize;
                parts.Insert(i + 1, spaces);
            }

            return;
        }
    }
}
