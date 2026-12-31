using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Painting.Skia;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Paths;

// The layout calculates areas of paths itself: the pixels of a shape that text flows around, and
// the rest of a path outside of others. Skia has to draw the same.
public sealed class PathAreaTests
{
    private const int Size = 60;
    private const int PathCount = 50;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void PixelsAreThoseOfSkia(int seed)
    {
        const int Tolerance = 12;
        var random = new Random(seed);
        for (var i = 0; i < PathCount; i++)
        {
            var path = CreatePath(random);
            var area = new PaintRect(random.Next(-5, 5), random.Next(-5, 5), Size, Size);
            var actual = FindCoverage(path, area);
            using var skiaPath = SkiaPaths.Create(path);
            var expected = Draw(area, canvas => Fill(canvas, skiaPath));
            AssertSimilar(expected, actual, (int)area.Width, Tolerance, $"path {i}");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AreaWithoutOthersIsThatOfSkia(int seed)
    {
        // If an edge is exactly between two rows of the large picture, the rounding decides about
        // one of 16 rows.
        const int Tolerance = 20;
        var random = new Random(seed);
        var area = new PaintRect(0, 0, Size, Size);
        for (var i = 0; i < PathCount; i++)
        {
            var source = CreatePath(random);
            List<PaintPath> others = [CreatePath(random)];
            if (random.Next(2) == 0)
            {
                others.Add(CreatePath(random));
            }

            using var result = SkiaPaths.Create(AreaCutter.Subtract(source, others));
            using var skiaSource = SkiaPaths.Create(source);
            var expected = Draw(area, canvas =>
            {
                Fill(canvas, skiaSource);
                foreach (var other in others)
                {
                    using var skiaOther = SkiaPaths.Create(other);
                    Fill(canvas, skiaOther, SKBlendMode.DstOut);
                }
            });

            AssertSimilar(expected, Draw(area, canvas => Fill(canvas, result)), Size, Tolerance, $"path {i}");
        }
    }

    [Theory]
    [InlineData("M10 10H50V50H10Z", 4, "M12 12H48V48H12Z")]
    [InlineData("M10 10H50V50H10Z", 60, "")]
    [InlineData("M10 10H50V50H10Z", 0, "M10 10H50V50H10Z")]
    public void StrokeMakesAreaSmaller(string source, float width, string expected)
    {
        var area = new PaintRect(0, 0, Size, Size);
        var result = AreaCutter.SubtractStroke(PaintPath.Parse(source), new StrokeStyle(width));
        Assert.Equal(FindCoverage(PaintPath.Parse(expected), area), FindCoverage(result, area));
    }

    // The points can come from a document, so they can have any value.
    [Theory]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NaN)]
    [InlineData(float.MaxValue)]
    [InlineData(1e30f)]
    public void ExtremeNumbersAreHarmless(float number)
    {
        var path = PaintPath.CreateLines([new Vector2(0, 0), new Vector2(number, 5), new Vector2(3, number)]);
        var area = new PaintRect(0, 0, Size, Size);
        Assert.Equal(Size * Size, FindCoverage(path, area).Length);
        Assert.NotNull(AreaCutter.Subtract(PaintPath.CreateRectangle(area), [path]));
        Assert.NotNull(AreaCutter.SubtractStroke(path, new StrokeStyle(3)));
    }

    private static byte[] FindCoverage(PaintPath path, PaintRect area)
    {
        return PathRasterizer.FindCoverage(path, area, TestContext.Current.CancellationToken);
    }

    private static PaintPath CreatePath(Random random)
    {
        const int MaximumPointCount = 6;
        var builder = new PaintPathBuilder();
        var partCount = random.Next(1, 3);
        for (var i = 0; i < partCount; i++)
        {
            builder.MoveTo(CreatePoint());
            var count = random.Next(2, MaximumPointCount);
            for (var j = 0; j < count; j++)
            {
                if (random.Next(3) == 0)
                {
                    builder.CurveTo(CreatePoint(), CreatePoint(), CreatePoint());
                }
                else
                {
                    builder.LineTo(CreatePoint());
                }
            }

            builder.Close();
        }

        return builder.Build().WithRule(random.Next(2) == 0);

        Vector2 CreatePoint()
        {
            return new Vector2(CreateNumber(), CreateNumber());
        }

        float CreateNumber()
        {
            return random.Next(2) == 0
                ? random.Next(7) * 10
                : (random.NextSingle() * (Size + 10)) - 5;
        }
    }

    private static void Fill(SKCanvas canvas, SKPath path, SKBlendMode mode = SKBlendMode.SrcOver)
    {
        using var paint = new SKPaint { IsAntialias = false, BlendMode = mode };
        canvas.DrawPath(path, paint);
    }

    // The soft edges of Skia are not very exact, so it draws a much larger picture with hard edges.
    // The result is the average for each pixel.
    private static byte[] Draw(PaintRect area, Action<SKCanvas> draw)
    {
        const int Scale = 16;
        var width = (int)area.Width;
        var info = new SKImageInfo(width * Scale, (int)area.Height * Scale, SKColorType.Alpha8, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear();
            canvas.Scale(Scale);
            canvas.Translate(-area.Left, -area.Top);
            draw(canvas);
        }

        var sums = new int[width * (int)area.Height];
        var pixels = bitmap.GetPixelSpan();
        for (var y = 0; y < info.Height; y++)
        {
            for (var x = 0; x < info.Width; x++)
            {
                sums[(y / Scale * width) + (x / Scale)] += pixels[(y * bitmap.RowBytes) + x];
            }
        }

        return Array.ConvertAll(sums, static sum => (byte)(sum / (Scale * Scale)));
    }

    private static void AssertSimilar(byte[] expected, byte[] actual, int width, int tolerance, string description)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            var isSimilar = Math.Abs(expected[i] - actual[i]) <= tolerance;
            Assert.True(isSimilar, $"The pixel {i % width},{i / width} of {description} is {actual[i]} instead of {expected[i]}.");
        }
    }
}
