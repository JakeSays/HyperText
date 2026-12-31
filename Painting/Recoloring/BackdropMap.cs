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

    private readonly Dictionary<int, List<Area>> _bands = [];
    private readonly List<Area> _largeAreas = [];
    private readonly Backdrop _paper;
    private int _count;

    // The paper is behind everything.
    public BackdropMap(Backdrop paper)
    {
        _paper = paper;
    }

    // Adds an area on top of the others.
    public void Add(PaintRect rect, Backdrop backdrop)
    {
        if (rect.IsEmpty)
        {
            return;
        }

        var area = new Area(rect, backdrop, _count);
        _count++;
        var isSmall = rect.Height < BandHeight * MaximumBandCount && MathF.Abs(rect.Top) < MaximumPosition;
        if (!isSmall)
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
        if (large is null || small is null)
        {
            return (large ?? small)?.Backdrop ?? _paper;
        }

        return large.Index > small.Index
            ? large.Backdrop
            : small.Backdrop;
    }

    private static int FindBand(float y)
    {
        return (int)MathF.Floor(y / BandHeight);
    }

    // The last area with the point, or null
    private static Area? FindIn(List<Area> areas, Vector2 point)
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

    private sealed class Area
    {
        public PaintRect Rect { get; }

        public Backdrop Backdrop { get; }

        // The place in the order of drawing
        public int Index { get; }

        public Area(PaintRect rect, Backdrop backdrop, int index)
        {
            Rect = rect;
            Backdrop = backdrop;
            Index = index;
        }
    }
}
