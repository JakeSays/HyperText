// Copyright (C) Research In Motion Limited 2010. All rights reserved.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Dom.Svg;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Svg;

// Finds the places and the directions for the symbols at a shape. There is one for each command of the path.
internal sealed class SvgMarkerFinder
{
    private const float HalfTurn = 180;

    private readonly List<SvgMarkerPosition> _positions = [];
    private PathCommand _previousCommand = PathCommand.Move;
    private Vector2 _origin;
    private Vector2 _start;
    private int _startIndex;

    // The direction at the end of the previous command, and at the start of the next one
    private Vector2 _incoming;
    private Vector2 _outgoing;
    private Vector2 _startOutgoing;

    private SvgMarkerFinder()
    {
    }

    public static List<SvgMarkerPosition> Find(PaintPath path)
    {
        var finder = new SvgMarkerFinder();
        var index = 0;
        foreach (var command in path.Commands)
        {
            var count = PathCommands.GetPointCount(command);
            finder.Add(command, path.Points.AsSpan(index, count));
            index += count;
        }

        return finder.Complete();
    }

    // An arc is several curves in the normal form of a path, but it only has symbols at its ends.
    public static List<SvgMarkerPosition> Find(ImmutableArray<SvgPathSegment> segments)
    {
        const int CurvePointCount = 3;
        var finder = new SvgMarkerFinder();
        foreach (var parts in SvgPathNormalizer.NormalizeEach(segments))
        {
            if (parts.IsEmpty)
            {
                continue;
            }

            var path = PaintPath.Create(parts);
            if (path.Points.Length <= CurvePointCount)
            {
                finder.Add(path.Commands[0], path.Points.AsSpan());
                continue;
            }

            finder.Add(PathCommand.Curve, [path.Points[0], path.Points[^2], path.Points[^1]]);
        }

        return finder.Complete();
    }

    private void Add(PathCommand command, ReadOnlySpan<Vector2> points)
    {
        FindTangents(command, points, out var position, out var startTangent, out var endTangent);
        _outgoing = startTangent;
        if (_previousCommand is PathCommand.Move)
        {
            _startOutgoing = _outgoing;
        }

        var startsPart = command is PathCommand.Move;
        if (_positions.Count > 0)
        {
            UpdateAngle(startsPart);
        }

        _incoming = endTangent;
        _origin = position;
        if (startsPart)
        {
            _start = position;
            _startIndex = _positions.Count;
        }

        _previousCommand = command;
        _positions.Add(new SvgMarkerPosition(position, 0));
    }

    private List<SvgMarkerPosition> Complete()
    {
        if (_positions.Count > 0)
        {
            UpdateAngle(true);
        }

        return _positions;
    }

    private void FindTangents(PathCommand command, ReadOnlySpan<Vector2> points, out Vector2 position, out Vector2 start, out Vector2 end)
    {
        switch (command)
        {
            case PathCommand.Move:
            case PathCommand.Line:
                position = points[0];
                start = position - _origin;
                end = start;
                break;
            case PathCommand.Curve:
                position = points[2];
                start = points[0] - _origin;
                end = points[2] - points[1];
                if (start == Vector2.Zero)
                {
                    FindTangents(points[0], points[1], points[2], out start, out end);
                }
                else if (end == Vector2.Zero)
                {
                    FindTangents(_origin, points[0], points[1], out start, out end);
                }

                break;
            case PathCommand.Close:
                // If the path is already at its start, the direction there is the one that counts.
                position = _start;
                start = _start - _origin;
                if (_previousCommand is not PathCommand.Move && start == Vector2.Zero)
                {
                    start = _startOutgoing;
                }

                end = start;
                break;
            case PathCommand.Arc:
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, "The command does not occur in a path of SVG.");
        }
    }

    // The directions of a curve with a single control point
    private static void FindTangents(Vector2 start, Vector2 control, Vector2 end, out Vector2 startTangent, out Vector2 endTangent)
    {
        startTangent = control - start;
        endTangent = end - control;
        if (startTangent == Vector2.Zero)
        {
            startTangent = endTangent;
        }
        else if (endTangent == Vector2.Zero)
        {
            endTangent = startTangent;
        }
    }

    private void UpdateAngle(bool endsPart)
    {
        if (_previousCommand is PathCommand.Close)
        {
            _outgoing = _startOutgoing;
        }

        var angle = FindAngle(endsPart);
        if (_previousCommand is PathCommand.Close)
        {
            // Both ends of a closed path are the same corner.
            _positions[_startIndex] = new SvgMarkerPosition(_positions[_startIndex].Point, angle);
        }

        _positions[^1] = new SvgMarkerPosition(_positions[^1].Point, angle);
    }

    private float FindAngle(bool endsPart)
    {
        var incomingAngle = ToDegrees(_incoming);
        var outgoingAngle = ToDegrees(_outgoing);
        if (_previousCommand is not PathCommand.Close)
        {
            if (endsPart)
            {
                return incomingAngle;
            }

            if (_previousCommand is PathCommand.Move)
            {
                return outgoingAngle;
            }
        }

        // The middle has to be on the inner side of the corner.
        var difference = incomingAngle - outgoingAngle;
        if (difference is > HalfTurn or <= -HalfTurn)
        {
            incomingAngle += 2 * HalfTurn;
        }

        return (incomingAngle + outgoingAngle) / 2;
    }

    private static float ToDegrees(Vector2 direction)
    {
        return float.RadiansToDegrees(MathF.Atan2(direction.Y, direction.X));
    }
}
