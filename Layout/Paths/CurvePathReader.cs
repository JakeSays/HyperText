// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Layout.Paths;

// Goes through the segments of a path. A copy of the reader can look ahead, and the original stays
// where it is.
internal struct CurvePathReader
{
    private readonly CurvePath _path;

    // Whether the segments are for a line along the path. The way back to the start of a closed
    // part is a segment of its own then, and a movement at the end of the path is left out.
    private readonly bool _isForLine;
    private int _commandIndex;
    private int _pointIndex;
    private int _weightIndex;
    private Vector2 _start;
    private Vector2 _point;

    public CurveSegment Current { get; private set; }

    public CurvePathReader(CurvePath path, bool isForLine)
    {
        _path = path;
        _isForLine = isForLine;
    }

    public bool MoveNext()
    {
        var commands = _path.Commands;
        if (_commandIndex == commands.Count || (_isForLine && _commandIndex == commands.Count - 1 && commands[_commandIndex] is CurveCommand.Move))
        {
            return false;
        }

        var command = commands[_commandIndex];
        if (command is CurveCommand.Close && _isForLine && _point != _start)
        {
            // The command itself follows with the next call.
            Current = new CurveSegment(CurveCommand.Line, _point, _start);
            _point = _start;
            return true;
        }

        _commandIndex++;
        var start = _point;
        switch (command)
        {
            case CurveCommand.Move:
                _start = ReadPoint();
                Current = new CurveSegment(command, _start, _start);
                break;
            case CurveCommand.Line:
                Current = new CurveSegment(command, start, ReadPoint());
                break;
            case CurveCommand.Quadratic:
                var quadraticControl = ReadPoint();
                Current = new CurveSegment(command, start, quadraticControl, default, ReadPoint());
                break;
            case CurveCommand.Conic:
                var conicControl = ReadPoint();
                Current = new CurveSegment(command, start, conicControl, default, ReadPoint(), _path.Weights[_weightIndex]);
                _weightIndex++;
                break;
            case CurveCommand.Cubic:
                var control1 = ReadPoint();
                var control2 = ReadPoint();
                Current = new CurveSegment(command, start, control1, control2, ReadPoint());
                break;
            case CurveCommand.Close:
                _point = _start;
                Current = new CurveSegment(command, start, _start);
                break;
            default:
                throw new InvalidOperationException($"The command {command} is not defined.");
        }

        return true;
    }

    private Vector2 ReadPoint()
    {
        _point = _path.Points[_pointIndex];
        _pointIndex++;
        return _point;
    }
}
