using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Std.Html.Controls.Printing;

namespace Std.Html.Controls.Tests.Printing;

// Reads the colors of a drawn page.
internal static class PagePixels
{
    private const int BytesPerPixel = 4;

    // The colors of a column of pixels from the top to the bottom. Each run of the same color counts once.
    public static string DescribeColumn(PaginatedDocument document, int page, int x)
    {
        var colors = new List<string>();
        var height = (int)document.PageSizes[page].Height;
        for (var y = 0; y < height; y++)
        {
            var name = Describe(FindColor(document, page, new PixelPoint(x, y)));
            if (colors.Count == 0 || colors[^1] != name)
            {
                colors.Add(name);
            }
        }

        return string.Join(' ', colors);
    }

    public static Color FindColor(PaginatedDocument document, int page, PixelPoint point, double dotsPerInch = 96)
    {
        var pixel = new byte[BytesPerPixel];
        var handle = GCHandle.Alloc(pixel, GCHandleType.Pinned);
        try
        {
            document.DrawPage(page, new PixelRect(point, new PixelSize(1, 1)), dotsPerInch, handle.AddrOfPinnedObject(), BytesPerPixel);
        }
        finally
        {
            handle.Free();
        }

        return Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    private static string Describe(Color color)
    {
        return color.ToUInt32() switch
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
