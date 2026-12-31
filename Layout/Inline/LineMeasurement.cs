// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// Finds the smallest and the largest useful width of the lines in a block. The first breaks the
// lines wherever possible. The second follows from the same lines: it is the sum of their widths up
// to a forced break.
internal sealed class LineMeasurement
{
    // As in Chromium, all lines have the style of the first one here.
    private readonly InlineContent _content;
    private readonly ConstraintSpace _space;
    private readonly LineBreaker _breaker;
    private readonly List<FloatWidth> _floats = [];
    private LayoutUnit _floatSize;
    private LayoutUnit _minimum;
    private LayoutUnit _maximum;

    // The width of the line if it only breaks at the necessary places, and the first item that it
    // does not contain yet
    private LayoutUnit _position;
    private int _nextItem;
    private bool _isAfterBreak = true;
    private bool _dependsOnBlockConstraints;

    // How many annotations are open at the next item. Their text is not in the line itself.
    private int _annotationDepth;

    // The size is that of the floating boxes beside the block.
    public LineMeasurement(InlineContent content, ConstraintSpace space, LayoutUnit floatSize)
    {
        _space = space;
        _floatSize = floatSize;
        _breaker = new LineBreaker(
            content,
            LineBreakMode.MinimumSize,
            space,
            new LineOpportunity(LayoutUnit.Zero),
            LeadingFloats.None,
            null,
            ExclusionSpace.Empty);
        _content = _breaker.Content;
    }

    public MinMaxSizesResult Compute()
    {
        if (_content.Block.IsInitialLetter)
        {
            return MeasureInitialLetter();
        }

        // The number of lines has an influence on repeated edges.
        var floatSize = _floatSize;
        var needsLines = _content.HasClonedEdges;
        do
        {
            var line = _breaker.NextLine();
            if (line.Parts.Count == 0)
            {
                break;
            }

            MeasureFloats(line);
            _minimum = LayoutUnit.Max(_minimum, line.Width);
            needsLines |= line.MayHaveRubyOverhang;
            AddLine(line);
        }
        while (!_breaker.IsFinished);

        _dependsOnBlockConstraints |= _breaker.DependsOnBlockConstraints;
        if (needsLines)
        {
            MeasureWithoutBreaks(floatSize);
        }
        else
        {
            AddTextUntil(_content.Items.Count);
            FinishLine();
        }

        var sizes = new MinMaxSizes(_minimum, LayoutUnit.Max(_minimum, _maximum));
        return new MinMaxSizesResult(sizes, _dependsOnBlockConstraints);
    }

    // An annotation that hangs over the text beside it depends on this text, so the largest width
    // needs lines of its own.
    private void MeasureWithoutBreaks(LayoutUnit floatSize)
    {
        _floats.Clear();
        _floatSize = floatSize;
        _maximum = LayoutUnit.Zero;
        var breaker = new LineBreaker(
            _content,
            LineBreakMode.MaximumSize,
            _space,
            new LineOpportunity(LayoutUnit.Maximum),
            LeadingFloats.None,
            null,
            ExclusionSpace.Empty)
        {
            MaximumSizes = _breaker.MaximumSizes,
        };
        do
        {
            var line = breaker.NextLine();
            if (line.Parts.Count == 0)
            {
                break;
            }

            MeasureFloats(line);
            _position = line.Width;
            FinishLine();
        }
        while (!breaker.IsFinished);
    }

    // The line of a large first letter does not have any optional breaks, so both sizes are equal.
    private MinMaxSizesResult MeasureInitialLetter()
    {
        do
        {
            var line = _breaker.NextLine();
            if (line.Parts.Count == 0)
            {
                break;
            }

            _minimum = LayoutUnit.Max(_minimum, InitialLetters.MeasureWidth(line));
        }
        while (!_breaker.IsFinished);

        return new MinMaxSizesResult(new MinMaxSizes(_minimum, _minimum), _breaker.DependsOnBlockConstraints);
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

    private void AddLine(LineInfo line)
    {
        if (_isAfterBreak)
        {
            _position += line.TextIndent;
            _isAfterBreak = false;
        }

        AddParts(line);
        if (line.HasForcedBreak)
        {
            AddTextUntil(line.EndItem);
            FinishLine();
            _position = LayoutUnit.Zero;
            _isAfterBreak = true;
        }
    }

    private void AddParts(LineInfo line)
    {
        foreach (var part in line.Parts)
        {
            switch (part.Item.Kind)
            {
                case InlineItemKind.Text:
                    // The width of a text is not the sum of the widths of its words, so the whole
                    // text counts later.
                    break;
                case InlineItemKind.Atomic:
                case InlineItemKind.BlockInInline:
                    _position += _breaker.MaximumSizes![part.Item.Index];
                    break;
                case InlineItemKind.Control when _content.Text[part.Item.Start] == '\t':
                    AddTabs(part);
                    break;
                case InlineItemKind.OpenRubyColumn when part.RubyColumn is { } column:
                    // A wide annotation that does not hang over only matters for the smallest
                    // width, as in Chrome.
                    AddParts(column.BaseLine);
                    break;
                case InlineItemKind.OpenRubyColumn:
                case InlineItemKind.CloseRubyColumn:
                case InlineItemKind.RubyPlaceholder:
                case InlineItemKind.InitialLetter:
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
    }

    private void AddTextUntil(int endItem)
    {
        for (; _nextItem < endItem; _nextItem++)
        {
            switch (_content.Items[_nextItem])
            {
                case { Kind: InlineItemKind.OpenTag, Node: LayoutInline { IsRubyAnnotation: true } }:
                    _annotationDepth++;
                    break;
                case { Kind: InlineItemKind.CloseTag, Node: LayoutInline { IsRubyAnnotation: true } }:
                    _annotationDepth--;
                    break;
                case { Kind: InlineItemKind.Text, Length: > 0, Shape: { } shape } when _annotationDepth == 0:
                    _position += shape.SnappedWidth.ClampNegativeToZero();
                    break;
                default:
                    break;
            }
        }
    }

    // The width of a tab depends on the text before it.
    private void AddTabs(LinePart part)
    {
        AddTextUntil(part.Item.Index);
        var block = _content.Block;
        var stops = TabStops.Create(block, part.Item.Style);
        var width = stops.GetWidth(_position) + (stops.Width * (part.Length - 1));
        _position += LayoutUnit.Ceiling(width).ClampNegativeToZero();
    }

    // Adds the floating boxes to the line, because they are beside it. The property "clear" moves
    // some of them below others.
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
