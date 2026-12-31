using System;
using System.Threading;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Paths;

// Finds how much of each pixel is inside of a path.
internal static class PathRasterizer
{
    // The result has one byte for each pixel of the area, whose edges are on whole pixels. The
    // number is 255 for a pixel that is completely inside.
    public static byte[] FindCoverage(PaintPath path, PaintRect area, CancellationToken cancellationToken = default)
    {
        var width = (int)area.Width;
        var height = (int)area.Height;
        var pixels = new byte[(long)width * height];
        var parts = AreaScanner.Scan(CurvePath.Create(path), path.IsEvenOdd, cancellationToken);

        // Parts beside each other and parts below each other can share pixels, so each row has to
        // be complete before its numbers become bytes.
        var row = new double[width];
        var currentRow = -1;
        var start = 0;
        while (start < parts.Count)
        {
            var end = start + 1;
            while (end < parts.Count && parts[end].Top == parts[start].Top)
            {
                end++;
            }

            var top = parts[start].Top - area.Top;
            var bottom = parts[start].Bottom - area.Top;
            var lastRow = int.Min((int)double.Ceiling(bottom), height);
            for (var y = int.Max((int)double.Floor(top), 0); y < lastRow; y++)
            {
                if (y != currentRow)
                {
                    FinishRow();
                    currentRow = y;
                }

                for (var i = start; i < end; i++)
                {
                    AddPart(row, parts[i], area.Left, area.Top + double.Max(top, y), area.Top + double.Min(bottom, y + 1));
                }
            }

            start = end;
        }

        FinishRow();
        return pixels;

        void FinishRow()
        {
            if (currentRow < 0)
            {
                return;
            }

            var target = pixels.AsSpan(currentRow * width, width);
            for (var x = 0; x < width; x++)
            {
                target[x] = (byte)double.Round(double.Clamp(row[x], 0, 1) * byte.MaxValue);
            }

            Array.Clear(row);
        }
    }

    // Adds the share of each pixel in a row that the part covers between two heights.
    private static void AddPart(double[] row, AreaPart part, double rowLeft, double top, double bottom)
    {
        var height = bottom - top;
        if (height <= 0)
        {
            return;
        }

        var upperShare = (top - part.Top) / (part.Bottom - part.Top);
        var lowerShare = (bottom - part.Top) / (part.Bottom - part.Top);
        var upperLeft = double.Lerp(part.UpperLeft, part.LowerLeft, upperShare) - rowLeft;
        var lowerLeft = double.Lerp(part.UpperLeft, part.LowerLeft, lowerShare) - rowLeft;
        var upperRight = double.Lerp(part.UpperRight, part.LowerRight, upperShare) - rowLeft;
        var lowerRight = double.Lerp(part.UpperRight, part.LowerRight, lowerShare) - rowLeft;
        var first = (int)double.Clamp(double.Floor(double.Min(upperLeft, lowerLeft)), 0, row.Length);
        var last = (int)double.Clamp(double.Ceiling(double.Max(upperRight, lowerRight)), 0, row.Length);
        for (var x = first; x < last; x++)
        {
            row[x] += height * (FindShareAfter(x, upperLeft, lowerLeft) - FindShareAfter(x, upperRight, lowerRight));
        }
    }

    // The share of a pixel on the right side of a line, which has these two places at the top and
    // at the bottom
    private static double FindShareAfter(int pixel, double upper, double lower)
    {
        var first = pixel + 1 - upper;
        var second = pixel + 1 - lower;
        return double.Abs(second - first) < 1e-9
            ? double.Clamp(first, 0, 1)
            : (Integrate(second) - Integrate(first)) / (second - first);
    }

    // The integral of a function that rises from 0 to 1 and stays there
    private static double Integrate(double value)
    {
        return value switch
        {
            <= 0 => 0,
            >= 1 => value - 0.5,
            _ => value * value / 2,
        };
    }
}
