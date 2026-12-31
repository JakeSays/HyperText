using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

// Calculates distances along a path. The jumps between its parts do not count.
internal sealed class SvgPathMeasure
{
    private readonly List<Part> _parts = [];

    // The place of a path that only consists of a start.
    private readonly DomPoint _firstPoint;

    public double Length { get; private set; }

    public bool IsEmpty { get; }

    public SvgPathMeasure(ImmutableArray<SvgPathSegment> segments)
    {
        IsEmpty = segments.IsEmpty;
        var current = default(DomPoint);
        var start = default(DomPoint);
        var results = SvgPathNormalizer.NormalizeEach(segments);
        for (var i = 0; i < results.Count; i++)
        {
            foreach (var segment in results[i])
            {
                var values = segment.Values;
                var end = segment.Kind is 'Z'
                    ? start
                    : new DomPoint(values[^2], values[^1]);
                switch (segment.Kind)
                {
                    case 'M':
                        start = end;
                        _firstPoint = i == 0
                            ? start
                            : _firstPoint;
                        break;
                    case 'L':
                    case 'Z':
                        Add(i, new(current, current, end, end));
                        break;
                    case 'C':
                        Add(i, new(current, new(values[0], values[1]), new(values[2], values[3]), end));
                        break;
                    default:
                        throw new InvalidOperationException("The normal form of a path does not contain this command.");
                }

                current = end;
            }
        }
    }

    // A distance outside of the path leads to one of its ends. The start is the first point even if
    // a jump follows it.
    public DomPoint GetPointAtLength(double distance)
    {
        if (_parts.Count == 0 || distance <= 0)
        {
            return _firstPoint;
        }

        var part = FindPart(distance);
        return part.Curve.GetPointAtLength(double.Clamp(distance - part.StartDistance, 0, part.Length));
    }

    // The start of the path belongs to its first command, and the end of a command still belongs to
    // it.
    public int GetSegmentIndex(double distance)
    {
        return distance <= 0 || _parts.Count == 0
            ? 0
            : FindPart(distance).SegmentIndex;
    }

    private void Add(int segmentIndex, CubicCurve curve)
    {
        var length = curve.GetLength();
        if (length > 0)
        {
            _parts.Add(new Part(segmentIndex, curve, Length, length));
            Length += length;
        }
    }

    private Part FindPart(double distance)
    {
        var first = 0;
        var last = _parts.Count - 1;
        while (first < last)
        {
            var middle = (first + last) / 2;
            if (distance <= _parts[middle].StartDistance + _parts[middle].Length)
            {
                last = middle;
            }
            else
            {
                first = middle + 1;
            }
        }

        return _parts[first];
    }

    private sealed class Part
    {
        public int SegmentIndex { get; }

        public CubicCurve Curve { get; }

        // From the start of the whole path.
        public double StartDistance { get; }

        public double Length { get; }

        public Part(int segmentIndex, CubicCurve curve, double startDistance, double length)
        {
            SegmentIndex = segmentIndex;
            Curve = curve;
            StartDistance = startDistance;
            Length = length;
        }
    }
}
