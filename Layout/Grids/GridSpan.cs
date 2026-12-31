// Copyright 2013 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Layout.Grids;

// The rows or the columns that something in a grid covers. The numbers are those of lines and start
// at zero, in contrast to the numbers in a style sheet.
internal readonly struct GridSpan : IEquatable<GridSpan>
{
    // The largest number of rows and of columns. It is that of Chromium.
    public const int MaximumTrackCount = 10_000_000;

    public static readonly GridSpan SingleAutomatic = CreateAutomatic(1);

    public GridSpanKind Kind { get; }

    public int Start { get; }

    public int End { get; }

    public int Size => End - Start;

    public bool IsAutomatic => Kind is GridSpanKind.Automatic;

    public bool IsRelative => Kind is GridSpanKind.Relative;

    public bool IsFinal => Kind is GridSpanKind.Final;

    private GridSpan(GridSpanKind kind, int start, int end)
    {
        Kind = kind;
        Start = start;
        End = end;
    }

    public static GridSpan CreateAutomatic(int size)
    {
        return new GridSpan(GridSpanKind.Automatic, 0, int.Clamp(size, 1, MaximumTrackCount));
    }

    public static GridSpan CreateRelative(int start, int end)
    {
        return CreateDefinite(GridSpanKind.Relative, start, end);
    }

    public static GridSpan CreateFinal(int start, int end)
    {
        return CreateDefinite(GridSpanKind.Final, start, end);
    }

    // The lines at both ends belong to the span.
    public bool Contains(int line)
    {
        return line >= Start && line <= End;
    }

    public GridSpan Move(int distance)
    {
        return CreateFinal(Start + distance, End + distance);
    }

    public GridSpan Intersect(int start, int end)
    {
        return CreateFinal(int.Max(Start, start), int.Min(End, end));
    }

    // The same place if the lines count from the other end. The argument is the number of the last
    // line.
    public GridSpan Reverse(int lastLine)
    {
        return CreateFinal(lastLine - End, lastLine - Start);
    }

    public bool Equals(GridSpan other)
    {
        return Kind == other.Kind && Start == other.Start && End == other.End;
    }

    public override bool Equals(object? obj)
    {
        return obj is GridSpan other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, Start, End);
    }

    public override string ToString()
    {
        return IsAutomatic
            ? $"span {End}"
            : $"{Start} to {End}";
    }

    public static bool operator ==(GridSpan left, GridSpan right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(GridSpan left, GridSpan right)
    {
        return !left.Equals(right);
    }

    // Every span has at least one track.
    private static GridSpan CreateDefinite(GridSpanKind kind, int start, int end)
    {
        var firstLine = int.Clamp(start, -MaximumTrackCount, MaximumTrackCount - 1);
        return new GridSpan(kind, firstLine, int.Clamp(end, firstLine + 1, MaximumTrackCount));
    }
}
