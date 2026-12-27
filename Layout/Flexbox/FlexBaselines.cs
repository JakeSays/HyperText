// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css.Properties;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Flexbox;

// Collects the baselines of a flexbox itself, which a line around it or a table cell needs.
internal sealed class FlexBaselines
{
    private readonly ComputedStyle _style;
    private LayoutUnit? _firstMajor;
    private LayoutUnit? _firstMinor;
    private LayoutUnit? _firstFallback;
    private LayoutUnit? _lastMajor;
    private LayoutUnit? _lastMinor;
    private LayoutUnit? _lastFallback;

    public LayoutUnit? First => _firstMajor ?? _firstMinor ?? _firstFallback;

    public LayoutUnit? Last => _lastMinor ?? _lastMajor ?? _lastFallback;

    public FlexBaselines(ComputedStyle style)
    {
        _style = style;
    }

    // The baseline of a box from its start. A box without text has one at its lower edge.
    public static LayoutUnit GetBaseline(BoxFragment fragment, CssWritingDirection direction, ComputedStyle container, bool isLast)
    {
        LayoutUnit? baseline = null;
        if (fragment.Style.Text.WritingMode == direction.WritingMode)
        {
            baseline = isLast
                ? fragment.LastBaseline
                : fragment.FirstBaseline;
        }

        return baseline ?? Synthesize(direction, container, fragment.GetSize(direction).Block);
    }

    public static LayoutUnit Synthesize(CssWritingDirection direction, ComputedStyle container, LayoutUnit blockSize)
    {
        if (container.HasCentralBaseline)
        {
            return blockSize / 2;
        }

        return direction.HasFlippedLines
            ? LayoutUnit.Zero
            : blockSize;
    }

    public void AddItem(BoxFragment fragment, LayoutUnit blockOffset, bool isFirstLine, bool isLastLine)
    {
        if (isFirstLine)
        {
            _firstFallback ??= blockOffset + GetBaseline(fragment, _style.Direction, _style, false);
        }

        if (isLastLine)
        {
            _lastFallback = blockOffset + GetBaseline(fragment, _style.Direction, _style, true);
        }
    }

    public void AddLine(FlexLine line, LayoutUnit offset, bool isFirst, bool isLast)
    {
        var major = offset + line.MajorBaseline;
        var minor = offset + line.CrossSize - line.MinorBaseline;
        if (isFirst)
        {
            _firstMajor = major;
            _firstMinor = minor;
        }

        if (isLast)
        {
            _lastMajor = major;
            _lastMinor = minor;
        }
    }
}
