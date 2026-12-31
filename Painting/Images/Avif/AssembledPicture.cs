using System;
using HyperText.Layout.Images.Avif;

namespace HyperText.Painting.Images.Avif;

// A picture that consists of several decoded ones
internal sealed class AssembledPicture : YuvPicture
{
    private readonly ushort[]?[] _planes = new ushort[]?[PlaneCount];

    // The format is that of the first tile.
    public AssembledPicture(int width, int height, YuvPicture tile, ColorDescription colors)
        : base(width, height, tile.Depth, tile.Layout, colors)
    {
        var usedPlanes = tile.Layout is PixelLayout.Gray
            ? 1
            : PlaneCount;
        for (var i = 0; i < usedPlanes; i++)
        {
            _planes[i] = new ushort[checked(GetPlaneWidth(i) * GetPlaneHeight(i))];
        }
    }

    public void Fill(int plane, ushort value)
    {
        _planes[plane]?.AsSpan().Fill(value);
    }

    // Copies a tile to its place. The result is false if the samples of the tile have another
    // format.
    public bool Add(YuvPicture tile, int left, int top)
    {
        if (tile.Depth != Depth || tile.Layout != Layout)
        {
            return false;
        }

        var row = new ushort[tile.Width];
        for (var plane = 0; plane < PlaneCount; plane++)
        {
            if (_planes[plane] is { } samples)
            {
                CopyPlane(tile, plane, samples, row, Reduce(left, GetPlaneWidth(plane) != Width), Reduce(top, GetPlaneHeight(plane) != Height));
            }
        }

        return true;
    }

    public override void CopyRow(int plane, int row, Span<ushort> target)
    {
        var width = GetPlaneWidth(plane);
        _planes[plane].AsSpan(row * width, width).CopyTo(target);
    }

    public override void Dispose()
    {
        // The arrays belong to the garbage collector.
    }

    private static int Reduce(int place, bool hasHalfSize)
    {
        return hasHalfSize
            ? place >> 1
            : place;
    }

    // Only the part inside of the whole picture is visible.
    private void CopyPlane(YuvPicture tile, int plane, ushort[] samples, ushort[] row, int left, int top)
    {
        var width = GetPlaneWidth(plane);
        var height = GetPlaneHeight(plane);
        var tileWidth = tile.GetPlaneWidth(plane);
        var firstColumn = Math.Max(0, -(long)left);
        var lastColumn = Math.Min(tileWidth, width - (long)left);
        var firstRow = Math.Max(0, -(long)top);
        var lastRow = Math.Min(tile.GetPlaneHeight(plane), height - (long)top);
        if (firstColumn >= lastColumn)
        {
            return;
        }

        for (var i = firstRow; i < lastRow; i++)
        {
            tile.CopyRow(plane, (int)i, row);
            var source = row.AsSpan((int)firstColumn, (int)(lastColumn - firstColumn));
            source.CopyTo(samples.AsSpan((int)((((long)top + i) * width) + left + firstColumn)));
        }
    }
}
