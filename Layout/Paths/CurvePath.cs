// Copyright 2006 The Android Open Source Project
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Paths;

// A path for calculations. Its rules are those of a path in Skia.
internal sealed class CurvePath
{
    // Where the current part of the path starts, as an index in the list of points
    private int _startIndex;

    public List<CurveCommand> Commands { get; } = [];

    // The points of all commands, one after the other
    public List<Vector2> Points { get; } = [];

    // The weights of all conic curves
    public List<float> Weights { get; } = [];

    public bool IsEmpty => Commands.Count == 0;

    // An infinite coordinate makes all calculations impossible.
    public bool IsFinite => Points.TrueForAll(VectorMath.IsFinite);

    public Vector2 LastPoint
    {
        get => Points[^1];
        set => Points[^1] = value;
    }

    public static CurvePath Create(PaintPath source)
    {
        var path = new CurvePath();
        var index = 0;
        foreach (var command in source.Commands)
        {
            var count = PathCommands.GetPointCount(command);
            var points = source.Points.AsSpan(index, count);
            index += count;
            switch (command)
            {
                case PathCommand.Move:
                    path.MoveTo(points[0]);
                    break;
                case PathCommand.Line:
                    path.LineTo(points[0]);
                    break;
                case PathCommand.Curve:
                    path.CubicTo(points[0], points[1], points[2]);
                    break;
                case PathCommand.Arc:
                    path.ConicTo(points[0], points[1], ConicCurve.QuarterWeight);
                    break;
                case PathCommand.Close:
                    path.Close();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(source), command, "The command is not defined.");
            }
        }

        return path;
    }

    public void MoveTo(Vector2 point)
    {
        _startIndex = Points.Count;
        Commands.Add(CurveCommand.Move);
        Points.Add(point);
    }

    public void LineTo(Vector2 point)
    {
        AddMissingMove();
        Commands.Add(CurveCommand.Line);
        Points.Add(point);
    }

    public void QuadraticTo(Vector2 control, Vector2 end)
    {
        AddMissingMove();
        Commands.Add(CurveCommand.Quadratic);
        Points.Add(control);
        Points.Add(end);
    }

    public void ConicTo(Vector2 control, Vector2 end, float weight)
    {
        if (weight == 1)
        {
            QuadraticTo(control, end);
            return;
        }

        AddMissingMove();
        Commands.Add(CurveCommand.Conic);
        Points.Add(control);
        Points.Add(end);
        Weights.Add(weight);
    }

    public void CubicTo(Vector2 control1, Vector2 control2, Vector2 end)
    {
        AddMissingMove();
        Commands.Add(CurveCommand.Cubic);
        Points.Add(control1);
        Points.Add(control2);
        Points.Add(end);
    }

    public void Close()
    {
        if (Commands.Count > 0 && Commands[^1] is not CurveCommand.Close)
        {
            Commands.Add(CurveCommand.Close);
        }
    }

    public void AddCircle(Vector2 center, float radius)
    {
        var right = new Vector2(radius, 0);
        var down = new Vector2(0, radius);
        MoveTo(center + right);
        ConicTo(center + right + down, center + down, ConicCurve.QuarterWeight);
        ConicTo(center - right + down, center - right, ConicCurve.QuarterWeight);
        ConicTo(center - right - down, center - down, ConicCurve.QuarterWeight);
        ConicTo(center + right - down, center + right, ConicCurve.QuarterWeight);
        Close();
    }

    public void Add(CurvePath other)
    {
        _startIndex = Points.Count + other._startIndex;
        Commands.AddRange(other.Commands);
        Points.AddRange(other.Points);
        Weights.AddRange(other.Weights);
    }

    // Adds the last part of another path from its end to its start. The last point has to be the
    // current one already.
    public void AddReversed(CurvePath other)
    {
        var point = other.Points.Count - 1;
        var weight = other.Weights.Count;
        foreach (var command in Enumerable.Reverse(other.Commands))
        {
            switch (command)
            {
                case CurveCommand.Move:
                    return;
                case CurveCommand.Line:
                    LineTo(other.Points[point - 1]);
                    point--;
                    break;
                case CurveCommand.Quadratic:
                    QuadraticTo(other.Points[point - 1], other.Points[point - 2]);
                    point -= 2;
                    break;
                case CurveCommand.Conic:
                    weight--;
                    ConicTo(other.Points[point - 1], other.Points[point - 2], other.Weights[weight]);
                    point -= 2;
                    break;
                case CurveCommand.Cubic:
                    CubicTo(other.Points[point - 1], other.Points[point - 2], other.Points[point - 3]);
                    point -= 3;
                    break;
                case CurveCommand.Close:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(other), command, "The command is not defined.");
            }
        }
    }

    public void Clear()
    {
        _startIndex = 0;
        Commands.Clear();
        Points.Clear();
        Weights.Clear();
    }

    // The smallest rectangle around the lines and curves
    public PaintRect FindTightBounds()
    {
        if (Points.Count == 0)
        {
            return default;
        }

        const int MaximumExtremeCount = 4;
        Span<float> positions = stackalloc float[MaximumExtremeCount];
        var minimum = Points[0];
        var maximum = Points[0];
        var reader = new CurvePathReader(this, false);
        while (reader.MoveNext())
        {
            var segment = reader.Current;
            Include(segment.End);
            switch (segment.Command)
            {
                case CurveCommand.Quadratic:
                    var quadratic = segment.ToQuadratic();
                    foreach (var position in positions[..quadratic.FindExtremes(positions)])
                    {
                        Include(quadratic.Evaluate(position));
                    }

                    break;
                case CurveCommand.Conic:
                    var conic = segment.ToConic();
                    foreach (var position in positions[..conic.FindExtremes(positions)])
                    {
                        Include(conic.Evaluate(position));
                    }

                    break;
                case CurveCommand.Cubic:
                    var cubic = segment.ToCubic();
                    foreach (var position in positions[..cubic.FindExtremes(positions)])
                    {
                        Include(cubic.Evaluate(position));
                    }

                    break;
                case CurveCommand.Move:
                case CurveCommand.Line:
                case CurveCommand.Close:
                    break;
                default:
                    throw new InvalidOperationException($"The command {segment.Command} is not defined.");
            }
        }

        return new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y);

        void Include(Vector2 point)
        {
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }
    }

    // A line after a closed part starts where this part did.
    private void AddMissingMove()
    {
        if (Commands.Count == 0)
        {
            MoveTo(Vector2.Zero);
        }
        else if (Commands[^1] is CurveCommand.Close)
        {
            MoveTo(Points[_startIndex]);
        }
    }
}
