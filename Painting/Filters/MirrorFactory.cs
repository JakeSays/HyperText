using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Painting.Filters;

// Creates a calculation that replaces everything outside of an area by the mirrored inside.
// SkiaSharp does not have the function of Skia for this.
internal static class MirrorFactory
{
    // Skia needs a picture of the whole area to repeat it.
    private const float MaximumRepeatedLength = 8192;
    private const float MaximumRepeatedPixelCount = 4_000_000;

    public static PaintFilter Create(PaintRect area)
    {
        var original = new OffsetFilter(null, default, area);
        return float.Max(area.Width, area.Height) <= MaximumRepeatedLength && area.Width * area.Height <= MaximumRepeatedPixelCount
            ? Repeat(original, area)
            : Surround(original, area);
    }

    private static TileFilter Repeat(PaintFilter original, PaintRect area)
    {
        // Far beyond the pixels that a filter can need
        const float Distance = 100_000;

        // The mirrored area beside the original one, and both again below
        var right = new MatrixFilter(original, CreateMirror(area.Right, null));
        var below = new MatrixFilter(original, CreateMirror(null, area.Bottom));
        var opposite = new MatrixFilter(original, CreateMirror(area.Right, area.Bottom));
        var tile = new MergeFilter([opposite, below, right, original], null);
        return new TileFilter(tile, PaintRect.FromSize(area.Left, area.Top, 2 * area.Width, 2 * area.Height), area.Expand(Distance));
    }

    // Large areas are mirrored only once at each side, because blurs are never as wide as that.
    private static MergeFilter Surround(PaintFilter original, PaintRect area)
    {
        ImmutableArray<float?> verticalMirrors = [area.Left, null, area.Right];
        ImmutableArray<float?> horizontalMirrors = [area.Top, null, area.Bottom];
        var copies = ImmutableArray.CreateBuilder<PaintFilter?>(verticalMirrors.Length * horizontalMirrors.Length);
        foreach (var x in verticalMirrors)
        {
            foreach (var y in horizontalMirrors)
            {
                var copy = x is null && y is null
                    ? original
                    : new MatrixFilter(original, CreateMirror(x, y));
                copies.Add(copy);
            }
        }

        return new MergeFilter(copies.MoveToImmutable(), null);
    }

    // The numbers are the places of a vertical and of a horizontal mirror.
    private static Matrix3x2 CreateMirror(float? x, float? y)
    {
        var scaleX = x is null
            ? 1
            : -1;
        var scaleY = y is null
            ? 1
            : -1;
        return new Matrix3x2(scaleX, 0, 0, scaleY, 2 * (x ?? 0), 2 * (y ?? 0));
    }
}
