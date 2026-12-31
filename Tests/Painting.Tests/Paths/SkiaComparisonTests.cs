using System;
using System.Linq;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Painting.Skia;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Paths;

// The layout calculates with paths itself. The results have to be those of Skia, which draws the
// same paths.
public sealed class SkiaComparisonTests
{
    private const int PathCount = 1000;

    // Compilers for other processors can combine a multiplication and an addition, which changes
    // the last digits.
    private const float RelativeTolerance = 1e-5f;

    // SkiaSharp contains an older version of Skia than Chrome. For the area around a line, it
    // calculates the tangents with a larger rounding error, and stops earlier if a curve goes back.
    // Apart from that, both have the same results.
    private const float BoundsTolerance = 1e-3f;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void LengthsAndPlacesAreTheSame(int seed)
    {
        var random = new Random(seed);
        for (var i = 0; i < PathCount; i++)
        {
            var path = CreatePath(random);
            using var skiaPath = SkiaPaths.Create(path);
            using var skiaMeasure = new SKPathMeasure(skiaPath);
            var contours = ContourMeasurer.Measure(CurvePath.Create(path));
            foreach (var contour in contours)
            {
                AssertClose(skiaMeasure.Length, contour.Length, path);
                foreach (var part in (ReadOnlySpan<float>)[0, 0.1f, 0.5f, 0.77f, 1])
                {
                    var distance = contour.Length * part;
                    Assert.True(skiaMeasure.GetPositionAndTangent(distance, out var skiaPoint, out var skiaDirection));
                    var point = contour.FindPoint(distance, out var direction)!.Value;
                    AssertClose(skiaPoint, point, path);
                    AssertClose(skiaDirection, direction, path);
                }

                skiaMeasure.NextContour();
            }

            Assert.False(contours.Count > 0 && skiaMeasure.Length > 0, "Skia found another part.");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void AreasOfLinesAreTheSame(int seed)
    {
        var random = new Random(seed);
        var otherAreaCount = 0;
        for (var i = 0; i < PathCount; i++)
        {
            var path = CreatePath(random);
            var style = CreateStyle(random);
            using var skiaPath = SkiaPaths.Create(path);
            using var paint = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                StrokeWidth = style.Width,
                StrokeMiter = style.MiterLimit,
                StrokeCap = style.Cap.ToSkia(),
                StrokeJoin = style.Join.ToSkia(),
            };
            using var skiaArea = paint.GetFillPath(skiaPath);
            var expectedBounds = skiaArea.ComputeTightBounds();
            var bounds = StrokeMeasurer.FindBounds(path, style);
            AssertClose(new SKPoint(expectedBounds.Left, expectedBounds.Top), bounds.TopLeft, path, BoundsTolerance);
            AssertClose(new SKPoint(expectedBounds.Right, expectedBounds.Bottom), bounds.BottomRight, path, BoundsTolerance);

            // Skia only has a shorter way for rectangles.
            if (!skiaPath.IsRect && !HasSamePoints(skiaArea, PathStroker.FindArea(CurvePath.Create(path), style)))
            {
                otherAreaCount++;
            }
        }

        // The other rounding can lead to another number of curves, but in most cases it does not.
        const int MaximumCount = PathCount / 10;
        Assert.InRange(otherAreaCount, 0, MaximumCount);
    }

    [Theory]
    [InlineData("M10 10H50V30H10Z", 4, "8 8 52 32")]
    [InlineData("M10 10H50V30H10V10", 4, "8 8 52 32")]
    // Closed rectangles have a line around them, even if their height is zero.
    [InlineData("M10 10H50V10H10Z", 4, "10 8 50 12")]
    [InlineData("M10 10H50", 4, "10 8 50 12")]
    [InlineData("M10 10", 4, "0 0 0 0")]
    [InlineData("", 4, "0 0 0 0")]
    [InlineData("M10 10H50V30", 0, "0 0 0 0")]
    [InlineData("M10 10H50M100 100V120", 2, "10 9 101 120")]
    [InlineData("M0 0L10 0Z L5 20", 2, "-0.97 -1 10 20.243")]
    public void BoundsOfLine(string path, float width, string expected)
    {
        var bounds = StrokeMeasurer.FindBounds(PaintPath.Parse(path), new StrokeStyle(width));
        var numbers = new[] { bounds.Left, bounds.Top, bounds.Right, bounds.Bottom };
        Assert.Equal(expected, string.Join(' ', numbers.Select(static number => FormattableString.Invariant($"{number:0.###}"))));
    }

    [Fact]
    public void InfiniteNumbersHaveNoEffect()
    {
        var path = PaintPath.CreateLines([new Vector2(1, 2), new Vector2(float.PositiveInfinity, 3)]);
        Assert.Equal(0, new PathMeasure(path).Length);
        Assert.Equal(default, StrokeMeasurer.FindBounds(path, new StrokeStyle(2)));
    }

    // The coordinates are often equal, so that lines go back, meet at right angles or do not have
    // any length.
    private static PaintPath CreatePath(Random random)
    {
        var builder = new PaintPathBuilder();
        var scale = random.Next(5) switch
        {
            0 => 0.05f,
            1 => 40,
            _ => 1,
        };
        var hasOnlyLines = random.Next(4) == 0;
        var count = random.Next(1, 9);
        if (random.Next(10) > 0)
        {
            builder.MoveTo(CreatePoint());
        }

        for (var i = 0; i < count; i++)
        {
            switch (random.Next(8))
            {
                case 0 when i > 0:
                    builder.MoveTo(CreatePoint());
                    break;
                case 1 when i > 0:
                    builder.Close();
                    break;
                case 2 or 3 when !hasOnlyLines:
                    builder.CurveTo(CreatePoint(), CreatePoint(), CreatePoint());
                    break;
                case 4 or 5 when !hasOnlyLines:
                    builder.ArcTo(CreatePoint(), CreatePoint());
                    break;
                default:
                    builder.LineTo(CreatePoint());
                    break;
            }
        }

        return builder.Build();

        Vector2 CreatePoint()
        {
            return new Vector2(CreateNumber(), CreateNumber()) * scale;
        }

        float CreateNumber()
        {
            return random.Next(3) == 0
                ? (random.NextSingle() * 100) - 20
                : random.Next(5) * 10;
        }
    }

    private static StrokeStyle CreateStyle(Random random)
    {
        var width = random.Next(4) switch
        {
            0 => random.NextSingle() * 0.2f,
            1 => random.NextSingle() * 60,
            _ => random.Next(1, 8),
        };
        var miterLimit = random.Next(3) switch
        {
            0 => 1,
            1 => 1 + (random.NextSingle() * 10),
            _ => StrokeStyle.DefaultMiterLimit,
        };
        return new StrokeStyle(width, (LineCap)random.Next(3), (LineJoin)random.Next(3), miterLimit, [], 0);
    }

    // Compares the kinds of all segments, and the points where they end.
    private static bool HasSamePoints(SKPath expected, CurvePath actual)
    {
        const int MaximumPointCount = 4;
        var points = new SKPoint[MaximumPointCount];
        var reader = new CurvePathReader(actual, false);
        using var iterator = expected.CreateRawIterator();
        while (iterator.Next(points) is var verb and not SKPathVerb.Done)
        {
            if (!reader.MoveNext())
            {
                return false;
            }

            var segment = reader.Current;
            var hasSamePoint = verb switch
            {
                SKPathVerb.Move => segment.Command is CurveCommand.Move && IsClose(points[0], segment.End),
                SKPathVerb.Line => segment.Command is CurveCommand.Line && IsClose(points[1], segment.End),
                SKPathVerb.Quad => segment.Command is CurveCommand.Quadratic && IsClose(points[2], segment.End),
                SKPathVerb.Conic => segment.Command is CurveCommand.Conic && IsClose(points[1], segment.Control1) && IsClose(points[2], segment.End),
                SKPathVerb.Close => segment.Command is CurveCommand.Close,
                _ => throw new InvalidOperationException($"The area contains the verb {verb}."),
            };
            if (!hasSamePoint)
            {
                return false;
            }
        }

        return !reader.MoveNext();
    }

    private static bool IsClose(SKPoint expected, Vector2 actual)
    {
        return IsClose(expected.X, actual.X, RelativeTolerance) && IsClose(expected.Y, actual.Y, RelativeTolerance);
    }

    private static bool IsClose(float expected, float actual, float tolerance)
    {
        return float.Abs(expected - actual) <= tolerance * float.Max(float.Abs(expected), 100);
    }

    private static void AssertClose(SKPoint expected, Vector2 actual, PaintPath path, float tolerance = RelativeTolerance)
    {
        AssertClose(expected.X, actual.X, path, tolerance);
        AssertClose(expected.Y, actual.Y, path, tolerance);
    }

    private static void AssertClose(float expected, float actual, PaintPath path, float tolerance = RelativeTolerance)
    {
        Assert.True(IsClose(expected, actual, tolerance), $"{actual} instead of {expected} in {Describe(path)}");
    }

    private static string Describe(PaintPath path)
    {
        return $"{string.Join(' ', path.Commands)}: {string.Join(' ', path.Points)}";
    }
}
