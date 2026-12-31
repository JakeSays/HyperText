// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// The spaces at the end of a line.
internal sealed partial class LineBreaker
{
    // The ruby columns around the part with the space at the end of the line, from the inside to
    // the outside
    private readonly List<LinePart> _trailingSpaceColumns = [];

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

        foreach (var columnPart in _trailingSpaceColumns)
        {
            var column = columnPart.RubyColumn!;
            column.BaseLine.Width = column.BaseLine.ComputeWidth();
            column.BaseLine.UpdateTextAlign();
            columnPart.InlineSize = column.Width;
        }

        if (wasSaturated || _trailingSpaceColumns.Count > 0)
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

        var width = _shapeWithoutSpace is null
            ? _trailingSpacePart.InlineSize
            : _trailingSpacePart.InlineSize - _shapeWithoutSpace.SnappedWidth;
        foreach (var part in _trailingSpaceColumns)
        {
            // A wide annotation can still need the room of the space.
            var column = part.RubyColumn!;
            width = part.InlineSize - LayoutUnit.Max(column.BaseLine.Width - width, column.Annotation.Width);
        }

        return width;
    }

    private void FindTrailingSpace()
    {
        _trailingSpaceColumns.Clear();
        if (_trailingSpace is not TrailingSpaceState.Unknown and not TrailingSpaceState.Collapsible)
        {
            _trailingSpacePart = null;
            return;
        }

        _trailingSpace = TrailingSpaceState.None;
        if (!FindTrailingSpace(_line))
        {
            _trailingSpacePart = null;
        }
    }

    // Returns false if the line does not have any content that decides about the space.
    private bool FindTrailingSpace(LineInfo line)
    {
        var parts = line.Parts;
        for (var i = parts.Count - 1; i >= 0; i--)
        {
            var part = parts[i];
            if (part.RubyColumn is { BaseLine: var baseLine })
            {
                if (!FindTrailingSpace(baseLine))
                {
                    continue;
                }

                if (_trailingSpacePart is not null)
                {
                    _trailingSpaceColumns.Add(part);
                }

                return true;
            }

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
                    return true;
                }
            }

            _trailingSpacePart = null;
            return true;
        }

        return false;
    }

    // The glyphs of a part that has lost its end. The last letters can look different after that.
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

    // Spaces at the end of a line have the direction of the paragraph, even if they are in a text
    // with another direction.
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
