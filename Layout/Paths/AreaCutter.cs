using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Paths;

// Calculates the area of a path outside of others. The result consists of straight lines, which are
// close enough to the curves that nobody can see the difference.
internal static class AreaCutter
{
    public static PaintPath Subtract(PaintPath source, List<PaintPath> others)
    {
        var paths = new List<CurvePath> { CurvePath.Create(source) };
        var areEvenOdd = new List<bool> { source.IsEvenOdd };
        foreach (var other in others)
        {
            paths.Add(CurvePath.Create(other));
            areEvenOdd.Add(other.IsEvenOdd);
        }

        return Connect(AreaScanner.Scan(paths, areEvenOdd));
    }

    // The area of a path that a line along the path does not cover
    public static PaintPath SubtractStroke(PaintPath source, StrokeStyle stroke)
    {
        var path = CurvePath.Create(source);
        return path.IsFinite
            ? Connect(AreaScanner.Scan([path, PathStroker.FindArea(path, stroke)], [source.IsEvenOdd, false]))
            : source;
    }

    // Joins parts below each other, so that the result has as few pieces as possible.
    private static PaintPath Connect(List<AreaPart> parts)
    {
        var openPieces = new List<Piece>();
        var pieces = new List<Piece>();
        foreach (var part in parts)
        {
            openPieces.RemoveAll(piece => piece.Bottom < part.Top);
            var piece = openPieces.Find(piece => piece.ContinuesWith(part));
            if (piece is null)
            {
                piece = new Piece(part);
                pieces.Add(piece);
                openPieces.Add(piece);
            }
            else
            {
                piece.Add(part);
            }
        }

        var path = new PaintPathBuilder();
        foreach (var piece in pieces)
        {
            piece.AddTo(path);
        }

        return path.Build();
    }

    // A piece whose sides only go downward
    private sealed class Piece
    {
        // Larger distances between two parts are steps in the edge.
        private const double Tolerance = 1e-4;

        private readonly List<Vector2> _left = [];
        private readonly List<Vector2> _right = [];
        private double _lowerLeft;
        private double _lowerRight;

        public double Bottom { get; private set; }

        public Piece(AreaPart part)
        {
            _left.Add(CreatePoint(part.UpperLeft, part.Top));
            _right.Add(CreatePoint(part.UpperRight, part.Top));
            Add(part);
        }

        public bool ContinuesWith(AreaPart part)
        {
            return part.Top == Bottom && double.Abs(part.UpperLeft - _lowerLeft) < Tolerance && double.Abs(part.UpperRight - _lowerRight) < Tolerance;
        }

        public void Add(AreaPart part)
        {
            Add(_left, CreatePoint(part.LowerLeft, part.Bottom));
            Add(_right, CreatePoint(part.LowerRight, part.Bottom));
            _lowerLeft = part.LowerLeft;
            _lowerRight = part.LowerRight;
            Bottom = part.Bottom;
        }

        // The points go clockwise around the area.
        public void AddTo(PaintPathBuilder path)
        {
            path.MoveTo(_left[0]);
            foreach (var point in _right)
            {
                path.LineTo(point);
            }

            for (var i = _left.Count; i >= 2; i--)
            {
                path.LineTo(_left[i - 1]);
            }

            path.Close();
        }

        private static Vector2 CreatePoint(double x, double y)
        {
            return new Vector2((float)x, (float)y);
        }

        // A point between two others on the same line is not necessary.
        private static void Add(List<Vector2> points, Vector2 point)
        {
            const float LineTolerance = 1e-3f;
            if (points.Count >= 2)
            {
                var start = points[^2];
                var middle = points[^1];
                var x = start.X + ((point.X - start.X) * (middle.Y - start.Y) / (point.Y - start.Y));
                if (float.Abs(middle.X - x) < LineTolerance)
                {
                    points[^1] = point;
                    return;
                }
            }

            points.Add(point);
        }
    }
}
