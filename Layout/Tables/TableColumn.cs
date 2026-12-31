// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Tables;

// How wide a column can be, after its elements and all of its cells.
internal sealed class TableColumn
{
    private const float FullPercentage = 100;

    private readonly bool _isFixedLayout;

    // These sizes are null as long as neither a cell nor an element defines them.
    public LayoutUnit? Minimum { get; set; }

    public LayoutUnit? Maximum { get; set; }

    public float? Percentage { get; set; }

    // The borders and paddings, if the percentage does not contain them.
    public LayoutUnit PercentageEdges { get; private set; }

    public bool IsConstrained { get; set; }

    // Whether "visibility: collapse" hides the column.
    public bool IsCollapsed { get; }

    // Whether the column only exists because of cells that span several columns. Then, it does not
    // need any width.
    public bool IsMergeable { get; set; }

    public bool IsFixed => IsConstrained && Percentage is null && Maximum is not null;

    // A column that does not have an element
    public TableColumn(bool isFixedLayout)
    {
        _isFixedLayout = isFixedLayout;
        IsMergeable = !isFixedLayout;
    }

    public TableColumn(ComputedStyle style, LayoutUnit? defaultSize, bool isFixedLayout)
    {
        _isFixedLayout = isFixedLayout;
        var styledSize = TableStyledSize.Create(style, true, LayoutUnit.Zero);
        var size = styledSize.Size ?? defaultSize;
        if (styledSize.Minimum is { } minimum && size is not null)
        {
            size = LayoutUnit.Max(size.Value, minimum);
        }

        Minimum = styledSize.Minimum ?? LayoutUnit.Zero;
        Maximum = size;
        Percentage = styledSize.Percentage == 0
            ? null
            : styledSize.Percentage;
        IsConstrained = size is not null;
        IsCollapsed = style.Text.Visibility is CssValueKeyword.Collapse;
        IsMergeable = !isFixedLayout && (size ?? LayoutUnit.Zero).IsZero && Percentage is null;
    }

    private TableColumn(TableColumn other)
    {
        _isFixedLayout = other._isFixedLayout;
        Minimum = other.Minimum;
        Maximum = other.Maximum;
        Percentage = other.Percentage;
        PercentageEdges = other.PercentageEdges;
        IsConstrained = other.IsConstrained;
        IsCollapsed = other.IsCollapsed;
        IsMergeable = other.IsMergeable;
    }

    public TableColumn Clone()
    {
        return new TableColumn(this);
    }

    public LayoutUnit ResolvePercentage(LayoutUnit tableSize)
    {
        var size = LayoutUnit.FromPixels(Percentage!.Value * tableSize.ToSingle() / FullPercentage) + PercentageEdges;
        return LayoutUnit.Max(Minimum ?? LayoutUnit.Zero, size);
    }

    public void Encompass(TableCellSize cell)
    {
        if (IsConstrained && _isFixedLayout)
        {
            return;
        }

        if (!_isFixedLayout)
        {
            IsMergeable = false;
        }

        if (Minimum is null)
        {
            Minimum = cell.Minimum;
            Maximum = cell.Maximum;
        }
        else
        {
            Minimum = LayoutUnit.Max(Minimum.Value, cell.Minimum);
            var cellMaximum = IsConstrained && !cell.IsConstrained
                ? cell.Minimum
                : cell.Maximum;
            Maximum = LayoutUnit.Max(Maximum ?? LayoutUnit.Zero, cellMaximum);
        }

        Maximum = LayoutUnit.Max(Minimum.Value, Maximum.Value);
        if (cell.Percentage is not null && !(cell.Percentage <= Percentage))
        {
            Percentage = cell.Percentage;
            PercentageEdges = cell.PercentageEdges;
        }

        IsConstrained |= cell.IsConstrained;
    }

    public void DefineSizes()
    {
        Minimum ??= LayoutUnit.Zero;
        Maximum ??= LayoutUnit.Zero;
    }
}
