// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Text;

// How far something reaches above and below a baseline.
internal struct LineMetrics : IEquatable<LineMetrics>
{
    // The metrics of nothing at all. Every union with others results in the others.
    public static readonly LineMetrics Empty = new(LayoutUnit.Minimum, LayoutUnit.Minimum);

    public LayoutUnit Ascent { get; set; }

    public LayoutUnit Descent { get; set; }

    public readonly LayoutUnit Height => Ascent + Descent;

    public readonly bool IsEmpty => Ascent == LayoutUnit.Minimum && Descent == LayoutUnit.Minimum;

    public LineMetrics(LayoutUnit ascent, LayoutUnit descent)
    {
        Ascent = ascent;
        Descent = descent;
    }

    public void Unite(LineMetrics other)
    {
        Ascent = LayoutUnit.Max(Ascent, other.Ascent);
        Descent = LayoutUnit.Max(Descent, other.Descent);
    }

    public void Add(LineMetrics other)
    {
        Ascent += other.Ascent;
        Descent += other.Descent;
    }

    // Moves everything down by the distance.
    public void Move(LayoutUnit distance)
    {
        Ascent -= distance;
        Descent += distance;
    }

    // The space above and below the text that results from the property "line-height".
    public readonly LineMetrics GetLeading(LayoutUnit lineHeight)
    {
        var space = lineHeight - Height;
        var above = LayoutUnit.FromPixels((space / 2).ToFloor());
        return new LineMetrics(above, space - above);
    }

    public readonly bool Equals(LineMetrics other)
    {
        return Ascent == other.Ascent && Descent == other.Descent;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is LineMetrics other && Equals(other);
    }

    public override readonly int GetHashCode()
    {
        return HashCode.Combine(Ascent, Descent);
    }

    public override readonly string ToString()
    {
        return $"{Ascent} {Descent}";
    }

    public static bool operator ==(LineMetrics left, LineMetrics right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(LineMetrics left, LineMetrics right)
    {
        return !left.Equals(right);
    }
}
