// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;
using Std.Html.Style;

namespace Std.Html.Layout.Inline;

// Finds the smallest and the largest useful width of the lines in a block. The first breaks the lines wherever possible. The
// second follows from the same lines: it is the sum of their widths up to a forced break.
internal sealed class LineMeasurement
{
    private readonly InlineContent _content;
    private readonly ConstraintSpace _space;
    private readonly List<FloatWidth> _floats = [];
    private LayoutUnit _floatSize;
    private LayoutUnit _minimum;
    private LayoutUnit _maximum;

    // The width of the line without optional breaks, and the first item that it does not contain yet
    private LayoutUnit _position;
    private int _nextItem;
    private bool _isAfterBreak = true;
    private bool _dependsOnBlockConstraints;

    // The size is that of the floating boxes beside the block.
    public LineMeasurement(InlineContent content, ConstraintSpace space, LayoutUnit floatSize)
    {
        _content = content;
        _space = space;
        _floatSize = floatSize;
    }

    public MinMaxSizesResult Compute()
    {
        var breaker = new LineBreaker(
            _content,
            LineBreakMode.MinimumSize,
            _space,
            new LineOpportunity(LayoutUnit.Zero),
            LeadingFloats.None,
            null,
            ExclusionSpace.Empty);
        do
        {
            var line = breaker.NextLine();
            if (line.Parts.Count == 0)
            {
                break;
            }

            MeasureFloats(line);
            _minimum = LayoutUnit.Max(_minimum, line.Width);
            AddLine(line, breaker);
        }
        while (!breaker.IsFinished);

        AddTextUntil(_content.Items.Count);
        FinishLine();
        _dependsOnBlockConstraints |= breaker.DependsOnBlockConstraints;
        var sizes = new MinMaxSizes(_minimum, LayoutUnit.Max(_minimum, _maximum));
        return new MinMaxSizesResult(sizes, _dependsOnBlockConstraints);
    }

    private void MeasureFloats(LineInfo line)
    {
        var blockStyle = _content.Block.Style;
        foreach (var part in line.Parts)
        {
            if (part.Item.Kind is not InlineItemKind.Float)
            {
                continue;
            }

            var box = part.Item.Box;
            var builder = new ConstraintSpaceBuilder(blockStyle, box.Style, box.Tree, true, true)
            {
                AvailableBlockSize = _space.AvailableSize.Block,
                PercentageBlockSize = box.Kind is LayoutBoxKind.Replaced
                    ? _space.ReplacedChildPercentageBlockSize
                    : _space.PercentageSize.Block,
            };
            var space = builder.Build();
            var result = BoxSizes.ComputeContribution(blockStyle, box, space);
            var margins = BoxEdges.ComputeMargins(space, box.Style, _space.Direction).InlineSum;
            _dependsOnBlockConstraints |= result.DependsOnBlockConstraints;
            _minimum = LayoutUnit.Max(_minimum, result.Sizes.Minimum + margins);
            _floats.Add(new FloatWidth(box.Style, result.Sizes.Maximum + margins));
        }
    }

    private void AddLine(LineInfo line, LineBreaker breaker)
    {
        if (_isAfterBreak)
        {
            _position += line.TextIndent;
            _isAfterBreak = false;
        }

        foreach (var part in line.Parts)
        {
            switch (part.Item.Kind)
            {
                case InlineItemKind.Text:
                    // The width of a text is not the sum of the widths of its words, so the whole text counts later.
                    break;
                case InlineItemKind.Atomic:
                case InlineItemKind.BlockInInline:
                    _position += breaker.MaximumSizes![part.Item.Index];
                    break;
                case InlineItemKind.Control when _content.Text[part.Item.Start] == '\t':
                    AddTabs(part);
                    break;
                case InlineItemKind.Control:
                case InlineItemKind.OpenTag:
                case InlineItemKind.CloseTag:
                case InlineItemKind.Float:
                case InlineItemKind.Absolute:
                case InlineItemKind.ListMarker:
                case InlineItemKind.BidiControl:
                    _position += part.InlineSize;
                    break;
                default:
                    throw new InvalidOperationException($"The kind {part.Item.Kind} is not defined.");
            }
        }

        if (line.HasForcedBreak)
        {
            AddTextUntil(line.EndItem);
            FinishLine();
            _position = LayoutUnit.Zero;
            _isAfterBreak = true;
        }
    }

    private void AddTextUntil(int endItem)
    {
        for (; _nextItem < endItem; _nextItem++)
        {
            if (_content.Items[_nextItem] is { Kind: InlineItemKind.Text, Length: > 0, Shape: { } shape })
            {
                _position += shape.SnappedWidth.ClampNegativeToZero();
            }
        }
    }

    // The width of a tab depends on the text before it.
    private void AddTabs(LinePart part)
    {
        AddTextUntil(part.Item.Index);
        var block = _content.Block;
        var stops = TabStops.Create(block.Tree, block.Style, part.Item.Style);
        var width = stops.GetWidth(_position) + (stops.Width * (part.Length - 1));
        _position += LayoutUnit.Ceiling(width).ClampNegativeToZero();
    }

    // Adds the floating boxes to the line, because they are beside it. The property "clear" moves some of them below others.
    private void FinishLine()
    {
        var lineSize = _position.ClampNegativeToZero();
        if (_floats.Count == 0)
        {
            _maximum = LayoutUnit.Max(_maximum, lineSize);
            return;
        }

        var isRightToLeft = _content.Block.Style.Direction.IsRightToLeft;
        var previousSide = FloatSides.None;
        foreach (var item in _floats)
        {
            if ((item.Style.GetClearSides(isRightToLeft) & previousSide) is not FloatSides.None)
            {
                _maximum = LayoutUnit.Max(_maximum, lineSize + _floatSize);
                _floatSize = LayoutUnit.Zero;
            }

            _floatSize += item.Size.ClampNegativeToZero();
            previousSide = item.Style.GetFloatSide(isRightToLeft) is FloatSide.Left
                ? FloatSides.Left
                : FloatSides.Right;
        }

        // The boxes beside the block only count for the first line that also has some of its own.
        _maximum = LayoutUnit.Max(_maximum, lineSize + _floatSize);
        _floatSize = LayoutUnit.Zero;
        _floats.Clear();
    }

    private readonly struct FloatWidth
    {
        public ComputedStyle Style { get; }

        public LayoutUnit Size { get; }

        public FloatWidth(ComputedStyle style, LayoutUnit size)
        {
            Style = style;
            Size = size;
        }
    }
}
