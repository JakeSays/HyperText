using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Recoloring;

// Remembers the areas that a page has filled, and finds what is behind a point. The page is divided
// into horizontal bands, so that a search only sees the areas close to the point.
internal sealed class BackdropMap
{
    private const float BandHeight = 256;

    // Areas that need more bands are in a list of their own.
    private const int MaximumBandCount = 8;

    // Farther away, floating-point numbers are not exact enough for bands. Only a transformation
    // can move something there.
    private const float MaximumPosition = 100_000_000;

    // A message could stack any number of areas. After so many of them, the search ends.
    private const int MaximumSearchCount = 200;

    private readonly Dictionary<int, List<BackdropArea>> _bands = [];
    private readonly List<BackdropArea> _largeAreas = [];

    // All areas in the order of drawing
    public List<BackdropArea> Areas { get; } = [];

    // What is behind everything
    public Backdrop Paper { get; }

    public BackdropMap(Backdrop paper)
    {
        Paper = paper;
    }

    // Adds an area on top of the others.
    public void Add(PaintRect rect, Backdrop backdrop)
    {
        if (rect.IsEmpty)
        {
            return;
        }

        var area = new BackdropArea(rect, backdrop, Areas.Count);
        Areas.Add(area);
        if (!IsSmall(rect))
        {
            _largeAreas.Add(area);
            return;
        }

        var last = FindBand(rect.Bottom);
        for (var band = FindBand(rect.Top); band <= last; band++)
        {
            if (!_bands.TryGetValue(band, out var areas))
            {
                areas = [];
                _bands.Add(band, areas);
            }

            areas.Add(area);
        }
    }

    public Backdrop Find(Vector2 point)
    {
        var large = FindIn(_largeAreas, point);
        var small = _bands.TryGetValue(FindBand(point.Y), out var areas)
            ? FindIn(areas, point)
            : null;
        return FindLast(large, small)?.Backdrop ?? Paper;
    }

    // What is behind all of an area, or null if this is not the same everywhere, or if the search
    // would last too long.
    public Backdrop? FindCommon(PaintRect rect)
    {
        if (rect.IsEmpty)
        {
            return Paper;
        }

        if (!IsSmall(rect) || !FindIn(_largeAreas, rect, out var last))
        {
            return null;
        }

        var lastBand = FindBand(rect.Bottom);
        for (var band = FindBand(rect.Top); band <= lastBand; band++)
        {
            if (!_bands.TryGetValue(band, out var areas))
            {
                continue;
            }

            if (!FindIn(areas, rect, out var area))
            {
                return null;
            }

            last = FindLast(last, area);
        }

        if (last is null)
        {
            return Paper;
        }

        return last.Rect.Contains(rect)
            ? last.Backdrop
            : null;
    }

    private static bool IsSmall(PaintRect rect)
    {
        return rect.Height < BandHeight * MaximumBandCount && MathF.Abs(rect.Top) < MaximumPosition;
    }

    private static int FindBand(float y)
    {
        return (int)MathF.Floor(y / BandHeight);
    }

    // The one that was drawn later
    private static BackdropArea? FindLast(BackdropArea? first, BackdropArea? second)
    {
        if (first is null || second is null)
        {
            return first ?? second;
        }

        return first.Index > second.Index
            ? first
            : second;
    }

    // The last area with the point, or null
    private static BackdropArea? FindIn(List<BackdropArea> areas, Vector2 point)
    {
        var end = int.Max(0, areas.Count - MaximumSearchCount);
        for (var i = areas.Count; i > end; i--)
        {
            if (areas[i - 1].Rect.Contains(point))
            {
                return areas[i - 1];
            }
        }

        return null;
    }

    // Finds the last area that touches the rectangle, or null. The result is false if there are too
    // many areas.
    private static bool FindIn(List<BackdropArea> areas, PaintRect rect, out BackdropArea? area)
    {
        area = null;
        var end = int.Max(0, areas.Count - MaximumSearchCount);
        for (var i = areas.Count; i > end; i--)
        {
            if (areas[i - 1].Rect.Intersects(rect))
            {
                area = areas[i - 1];
                return true;
            }
        }

        return end == 0;
    }
}
