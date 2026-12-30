// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Flexbox;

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

    public void AddItem(BoxFragment fragment, LayoutUnit blockOffset, bool isFirstLine, bool isLastLine)
    {
        if (isFirstLine)
        {
            _firstFallback ??= blockOffset + Baselines.GetBaseline(fragment, _style.Direction, _style, false);
        }

        if (isLastLine)
        {
            _lastFallback = blockOffset + Baselines.GetBaseline(fragment, _style.Direction, _style, true);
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
