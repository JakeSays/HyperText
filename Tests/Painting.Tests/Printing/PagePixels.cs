using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using HyperText.Painting.Printing;
using SkiaSharp;

namespace HyperText.Painting.Tests.Printing;

// Reads the colors of a drawn page.
internal static class PagePixels
{
    private const int BytesPerPixel = 4;

    // The colors in the middle of all pages whose width is 100
    public static string Describe(PaginatedDocument document)
    {
        const int Middle = 50;
        return string.Join(" | ", Enumerable.Range(0, document.PageSizes.Length).Select(page => DescribeColumn(document, page, Middle)));
    }

    // The colors of a column of pixels from the top to the bottom. Each run of the same color
    // counts once.
    public static string DescribeColumn(PaginatedDocument document, int page, int x)
    {
        var colors = new List<string>();
        var height = (int)document.PageSizes[page].Height;
        for (var y = 0; y < height; y++)
        {
            var name = Describe(FindColor(document, page, x, y));
            if (colors.Count == 0 || colors[^1] != name)
            {
                colors.Add(name);
            }
        }

        return string.Join(' ', colors);
    }

    public static SKColor FindColor(PaginatedDocument document, int page, int x, int y, double dotsPerInch = 96)
    {
        var pixel = new byte[BytesPerPixel];
        var handle = GCHandle.Alloc(pixel, GCHandleType.Pinned);
        try
        {
            document.DrawPage(page, new Rectangle(x, y, 1, 1), dotsPerInch, handle.AddrOfPinnedObject(), BytesPerPixel);
        }
        finally
        {
            handle.Free();
        }

        return new SKColor(pixel[2], pixel[1], pixel[0], pixel[3]);
    }

    private static string Describe(SKColor color)
    {
        return (uint)color switch
        {
            0xFFFFFFFF => "white",
            0xFFFF0000 => "red",
            0xFF00FF00 => "lime",
            0xFF0000FF => "blue",
            0xFFFFFF00 => "yellow",
            _ => "other",
        };
    }
}
