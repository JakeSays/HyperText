// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Constraints;

// Creates the space for a child. All sizes are in the direction of the container. If the lines of
// the child run across those of the container, the builder exchanges them.
internal readonly struct ConstraintSpaceBuilder
{
    private readonly ConstraintSpace _space;
    private readonly bool _isParallel;

    // The length of a line in a child with orthogonal lines, if the container does not have a
    // height.
    private readonly LayoutUnit _orthogonalFallbackSize;

    public LogicalSize AvailableSize
    {
        set
        {
            var size = Convert(value);
            _space.AvailableSize = size;
            _space.PercentageSize = size;
        }
    }

    // This has to follow after the available size.
    public LogicalSize PercentageSize
    {
        set => _space.PercentageSize = Convert(value);
    }

    // The heights alone, for a box that only gets measured. The width is not known then.
    public LayoutUnit AvailableBlockSize
    {
        set => AvailableSize = new LogicalSize(LayoutUnit.Indefinite, value);
    }

    public LayoutUnit PercentageBlockSize
    {
        set => PercentageSize = new LogicalSize(LayoutUnit.Indefinite, value);
    }

    public LayoutUnit ReplacedChildPercentageBlockSize
    {
        set => _space.ReplacedChildPercentageBlockSize = value;
    }

    public bool IsFixedInlineSize
    {
        set
        {
            if (_isParallel)
            {
                _space.IsFixedInlineSize = value;
            }
            else
            {
                _space.IsFixedBlockSize = value;
            }
        }
    }

    public bool IsFixedBlockSize
    {
        set
        {
            if (_isParallel)
            {
                _space.IsFixedBlockSize = value;
            }
            else
            {
                _space.IsFixedInlineSize = value;
            }
        }
    }

    public bool IsInitialBlockSizeIndefinite
    {
        set => _space.IsInitialBlockSizeIndefinite = value && _isParallel;
    }

    public AutoSizeBehavior InlineAutoBehavior
    {
        set
        {
            if (_isParallel)
            {
                _space.InlineAutoBehavior = value;
            }
            else
            {
                _space.BlockAutoBehavior = value;
            }
        }
    }

    public AutoSizeBehavior BlockAutoBehavior
    {
        set
        {
            if (_isParallel)
            {
                _space.BlockAutoBehavior = value;
            }
            else
            {
                _space.InlineAutoBehavior = value;
            }
        }
    }

    public bool SharesAnnotationSpace
    {
        set => _space.SharesAnnotationSpace = value;
    }

    // Whether the layout of the container is only a measurement.
    public bool IsContainerMeasuring
    {
        set => _space.IsMeasuring |= value;
    }

    public ConstraintSpaceBuilder(
        ComputedStyle containerStyle,
        ComputedStyle style,
        LayoutTree tree,
        bool isNewFormattingContext,
        bool isMeasuring = false)
        : this(containerStyle.Direction, style.Direction, isNewFormattingContext, isMeasuring)
    {
        if (!_isParallel)
        {
            tree.HasOrthogonalRoots = true;
            _orthogonalFallbackSize = FindOrthogonalFallbackSize(containerStyle, tree);
        }
    }

    // This is for a child whose lines have the direction of those of its container.
    public ConstraintSpaceBuilder(CssWritingDirection direction, bool isNewFormattingContext)
        : this(direction, direction, isNewFormattingContext, false)
    {
    }

    private ConstraintSpaceBuilder(
        CssWritingDirection containerDirection,
        CssWritingDirection direction,
        bool isNewFormattingContext,
        bool isMeasuring,
        LayoutUnit orthogonalFallbackSize = default)
    {
        _orthogonalFallbackSize = orthogonalFallbackSize;
        _isParallel = containerDirection.IsParallelTo(direction);
        _space = new ConstraintSpace(direction)
        {
            IsNewFormattingContext = isNewFormattingContext,
            IsOrthogonalRoot = !_isParallel,
            IsMeasuring = isMeasuring,
            IsOwnMeasurement = isMeasuring,
        };
    }

    // In a cell, only the window limits the length of orthogonal lines, and not the table.
    public static ConstraintSpaceBuilder CreateForCell(ComputedStyle tableStyle, LayoutTableCell cell, bool isMeasuring)
    {
        var windowSize = tableStyle.Direction.ToLogical(cell.Tree.WindowSize).Block;
        cell.Tree.HasOrthogonalRoots |= !tableStyle.Direction.IsParallelTo(cell.Style.Direction);
        return new ConstraintSpaceBuilder(tableStyle.Direction, cell.Style.Direction, true, isMeasuring, windowSize);
    }

    // In a grid, the length of orthogonal lines stays unknown until the rows have a height.
    public static ConstraintSpaceBuilder CreateForGridItem(
        CssWritingDirection containerDirection,
        CssWritingDirection direction,
        bool isMeasuring)
    {
        return new ConstraintSpaceBuilder(containerDirection, direction, true, isMeasuring, LayoutUnit.Indefinite);
    }

    public void SetIgnoredMarginsForStretch(CssWritingDirection containerDirection, LogicalSides sides)
    {
        _space.IgnoredMarginsForStretch = containerDirection.ToLogical(sides, _space.Direction);
    }

    // The properties of the result that do not have a direction can still be set.
    public ConstraintSpace Build()
    {
        return _space;
    }

    // The window limits the length of the lines, and so does the container if its height is known.
    private static LayoutUnit FindOrthogonalFallbackSize(ComputedStyle containerStyle, LayoutTree tree)
    {
        var windowSize = containerStyle.Direction.ToLogical(tree.WindowSize).Block;
        var maximumSize = ToPixels(containerStyle.LogicalMaxHeight) ?? LayoutUnit.Maximum;
        var size = ToPixels(containerStyle.LogicalHeight) ?? maximumSize;
        var minimumSize = ToPixels(containerStyle.LogicalMinHeight) ?? LayoutUnit.Zero;
        size = LayoutUnit.Max(minimumSize, LayoutUnit.Min(size, maximumSize));
        if (containerStyle.IsBorderBox)
        {
            var paddingStart = containerStyle.GetPadding(containerStyle.Direction.Resolve(CssLogicalSide.BlockStart));
            var paddingEnd = containerStyle.GetPadding(containerStyle.Direction.Resolve(CssLogicalSide.BlockEnd));
            if (!paddingStart.IsPixels || !paddingEnd.IsPixels)
            {
                return windowSize;
            }

            var border = containerStyle.Direction.ToLogical(containerStyle.Borders).BlockSum;
            size = (size - border - LayoutUnit.FromPixels(paddingStart.Number + paddingEnd.Number)).ClampNegativeToZero();
        }

        return LayoutUnit.Min(size, windowSize);
    }

    private static LayoutUnit? ToPixels(StyleLength length)
    {
        return length.IsPixels
            ? LayoutUnit.FromPixels(length.Number)
            : null;
    }

    private LogicalSize Convert(LogicalSize size)
    {
        if (_isParallel)
        {
            return size;
        }

        var inlineSize = size.Block.IsIndefinite
            ? _orthogonalFallbackSize
            : size.Block;
        return new LogicalSize(inlineSize, size.Inline);
    }
}
