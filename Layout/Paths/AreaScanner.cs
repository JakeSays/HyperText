using System;
using System.Collections.Generic;
using System.Threading;

namespace HyperText.Layout.Paths;

// Splits the area of a shape into simple parts, from the top to the bottom. Other shapes can cut
// something off.
internal sealed class AreaScanner
{
    // Smaller differences are only errors of the calculation, in pixels.
    private const double Tolerance = 1e-5;

    private readonly List<AreaEdge> _edges = [];

    // Whether the even-odd rule applies to each shape.
    private readonly bool[] _isEvenOdd;
    private readonly int[] _windings;

    // The edges at the current height, from left to right
    private readonly List<AreaEdge> _activeEdges = [];

    // In the order of their height. Parts beside each other have the same top and the same bottom.
    private readonly List<AreaPart> _parts = [];

    private AreaScanner(int shapeCount)
    {
        _isEvenOdd = new bool[shapeCount];
        _windings = new int[shapeCount];
    }

    // The result is empty if a coordinate is infinite.
    public static List<AreaPart> Scan(CurvePath path, bool isEvenOdd, CancellationToken cancellationToken = default)
    {
        return Scan([path], [isEvenOdd], cancellationToken);
    }

    // The parts of the first path that are outside of all others
    public static List<AreaPart> Scan(List<CurvePath> paths, List<bool> areEvenOdd, CancellationToken cancellationToken = default)
    {
        var scanner = new AreaScanner(paths.Count);
        for (var i = 0; i < paths.Count; i++)
        {
            if (!paths[i].IsFinite)
            {
                return [];
            }

            scanner._isEvenOdd[i] = areEvenOdd[i];
            scanner.AddEdges(paths[i], i);
        }

        scanner.Run(cancellationToken);
        return scanner._parts;
    }

    private void AddEdges(CurvePath path, int shape)
    {
        foreach (var points in PathFlattener.Flatten(path))
        {
            var previous = points[^1];
            foreach (var point in points)
            {
                if (point.Y != previous.Y)
                {
                    _edges.Add(new AreaEdge(previous, point, shape));
                }

                previous = point;
            }
        }
    }

    private void Run(CancellationToken cancellationToken)
    {
        var heights = new SortedSet<double>();
        foreach (var edge in _edges)
        {
            heights.Add(edge.Top);
            heights.Add(edge.Bottom);
        }

        _edges.Sort(static (first, second) => first.Top.CompareTo(second.Top));
        var nextEdge = 0;
        double? top = null;
        foreach (var bottom in heights)
        {
            if (top is { } start)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _activeEdges.RemoveAll(edge => edge.Bottom <= start);
                while (nextEdge < _edges.Count && _edges[nextEdge].Top <= start)
                {
                    _activeEdges.Add(_edges[nextEdge]);
                    nextEdge++;
                }

                AddBand(start, bottom);
            }

            top = bottom;
        }
    }

    // No edge starts or ends between the two heights, but edges can cross each other.
    private void AddBand(double top, double bottom)
    {
        var start = top;
        while (start < bottom)
        {
            Sort(start, bottom);
            var end = FindCrossing(start, bottom);
            AddParts(start, end);
            start = end;
        }
    }

    // Edges at the same place have the order that they have a bit below.
    private void Sort(double top, double bottom)
    {
        var next = double.Min(top + Tolerance, bottom);
        _activeEdges.Sort((first, second) => first.FindX(next).CompareTo(second.FindX(next)));
    }

    // The height of the first place where two edges cross each other, or the bottom
    private double FindCrossing(double top, double bottom)
    {
        var result = bottom;
        for (var i = 1; i < _activeEdges.Count; i++)
        {
            var left = _activeEdges[i - 1];
            var right = _activeEdges[i];
            var upperDistance = right.FindX(top) - left.FindX(top);
            var lowerDistance = right.FindX(bottom) - left.FindX(bottom);
            if (lowerDistance < 0 && upperDistance > 0)
            {
                var crossing = top + ((bottom - top) * upperDistance / (upperDistance - lowerDistance));

                // Each step has a certain size, so that rounding errors cannot repeat it forever.
                result = double.Min(result, double.Max(crossing, top + Tolerance));
            }
        }

        return result;
    }

    private void AddParts(double top, double bottom)
    {
        Array.Clear(_windings);
        AreaEdge? left = null;
        foreach (var edge in _activeEdges)
        {
            _windings[edge.Shape] += edge.Winding;
            var isInside = IsInside();
            if (isInside && left is null)
            {
                left = edge;
            }
            else if (!isInside && left is not null)
            {
                AddPart(top, bottom, left, edge);
                left = null;
            }
        }
    }

    private void AddPart(double top, double bottom, AreaEdge left, AreaEdge right)
    {
        var part = new AreaPart(top, bottom, left.FindX(top), left.FindX(bottom), right.FindX(top), right.FindX(bottom));
        if (part.UpperRight - part.UpperLeft > Tolerance || part.LowerRight - part.LowerLeft > Tolerance)
        {
            _parts.Add(part);
        }
    }

    // Whether the place after the last edge is inside of the first shape, and outside of the
    // others.
    private bool IsInside()
    {
        for (var i = 0; i < _windings.Length; i++)
        {
            var isInShape = _isEvenOdd[i]
                ? _windings[i] % 2 != 0
                : _windings[i] != 0;
            if (isInShape == i > 0)
            {
                return false;
            }
        }

        return true;
    }
}
