// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Geometry;

// Margins that touch each other and therefore become one: the largest positive one plus the
// smallest negative one.
internal struct MarginStrut : IEquatable<MarginStrut>
{
    private LayoutUnit _positiveMargin;
    private LayoutUnit _negativeMargin;

    // Margins of the default style sheet, which old documents ignore at the end of some boxes.
    // These are always positive.
    private LayoutUnit _quirkyMargin;

    // Whether margins of the default style sheet do not count, because this is the start of such a
    // box.
    public bool IsQuirkyContainerStart { get; set; }

    // Whether all margins disappear, because this is the start of a page that the content did not
    // demand.
    public bool DiscardsMargins { get; set; }

    // Whether further margins do not count, because this is the start of a box with the property
    // "margin-trim".
    public bool TrimsMargins { get; set; }

    public readonly LayoutUnit Sum => LayoutUnit.Max(_quirkyMargin, _positiveMargin) + _negativeMargin;

    // The sum for the end of a box in an old document, where margins of the default style sheet do
    // not count.
    public readonly LayoutUnit QuirkyContainerSum => _positiveMargin + _negativeMargin;

    public readonly bool IsEmpty => _positiveMargin.IsZero && _negativeMargin.IsZero && _quirkyMargin.IsZero;

    public void Append(LayoutUnit margin, bool isQuirky)
    {
        if ((IsQuirkyContainerStart && isQuirky) || DiscardsMargins || TrimsMargins)
        {
            return;
        }

        if (margin < LayoutUnit.Zero)
        {
            _negativeMargin = LayoutUnit.Min(margin, _negativeMargin);
        }
        else if (isQuirky)
        {
            _quirkyMargin = LayoutUnit.Max(margin, _quirkyMargin);
        }
        else
        {
            _positiveMargin = LayoutUnit.Max(margin, _positiveMargin);
        }
    }

    public readonly bool Equals(MarginStrut other)
    {
        return _positiveMargin == other._positiveMargin
            && _negativeMargin == other._negativeMargin
            && _quirkyMargin == other._quirkyMargin
            && IsQuirkyContainerStart == other.IsQuirkyContainerStart
            && DiscardsMargins == other.DiscardsMargins
            && TrimsMargins == other.TrimsMargins;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is MarginStrut other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(_positiveMargin, _negativeMargin, _quirkyMargin, IsQuirkyContainerStart, DiscardsMargins, TrimsMargins);
    }

    public override readonly string ToString()
    {
        return $"{_positiveMargin} {_negativeMargin} {_quirkyMargin}";
    }

    public static bool operator ==(MarginStrut left, MarginStrut right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(MarginStrut left, MarginStrut right)
    {
        return !left.Equals(right);
    }
}
