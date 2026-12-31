using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Numerics;
using HyperText.Css.Values;
using HyperText.Painting.Images;
using HyperText.Painting.Tests.Boxes;
using HyperText.Style;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// The images of the property "cursor"
public sealed class CursorImageTests
{
    private const string File = "cid:a";

    // The host only gets a request if somebody can move the mouse over the page.
    [Fact]
    public void PageRequestsImagesForMouse()
    {
        using var page = new DrawnPage("<div style=\"cursor: url(cid:a), url(cid:b) 1 2, auto\"><p>text<p>text</div>");
        Assert.Empty(page.Images.DequeueRequests());

        page.Images.LoadsCursors = true;
        page.UpdateFiles();
        Assert.Equal([File, "cid:b"], page.Images.DequeueRequests().Select(static request => request.ResolvedUri));
    }

    [Theory]
    [InlineData("width='20' height='10'", "url(cid:a) 3 4", "97 46 20 10", "6 8")]
    [InlineData("width='20' height='10'", "url(cid:a)", "100 50 20 10", "0 0")]
    [InlineData("width='20' height='10'", "url(cid:a) 30 -5", "81 50 20 10", "38 0")]
    [InlineData("width='20' height='10'", "image-set('cid:a' 1x) 3 4", "97 46 20 10", "6 8")]
    [InlineData("width='128' height='128'", "url(cid:a)", "100 50 128 128", "0 0")]
    [InlineData("width='128.5' height='10'", "url(cid:a)", null, null)]
    [InlineData("width='0' height='10'", "url(cid:a)", null, null)]
    [InlineData("viewBox='0 0 10 20'", "url(cid:a)", "100 50 16 32", "0 0")]
    [InlineData("", "url(cid:a)", "100 50 32 32", "0 0")]
    [InlineData("width='20' height='10'", "url(cid:b)", null, null)]
    public void ImageHasSizeAndHotspot(string attributes, string value, string? expectedArea, string? expectedHotspot)
    {
        using var page = CreatePage(value);
        page.AddFile(File, $"<svg xmlns='http://www.w3.org/2000/svg' {attributes}/>");
        var image = FindImage(page);
        Assert.Equal(expectedArea, DescribeArea(image));
        Assert.Equal(expectedHotspot, DescribeHotspot(image, 2));
    }

    // The zoom of the page changes the page, but not the mouse pointer.
    [Fact]
    public void ZoomOfElementDoesNotCount()
    {
        using var page = CreatePage("url(cid:a) 3 4", "zoom: 3");
        page.AddFile(File, "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='10'/>");
        Assert.Equal("97 46 20 10", DescribeArea(FindImage(page)));
    }

    [Fact]
    public void FileHasPixelsOfScreen()
    {
        using var page = CreatePage("url(cid:a)");
        page.AddFile(File, "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='10'><rect x='10' width='10' height='10' fill='#f00'/></svg>");
        using var bitmap = SKBitmap.Decode(FindImage(page)!.CreatePng(1.5f));
        Assert.Equal(30, bitmap.Width);
        Assert.Equal(15, bitmap.Height);
        Assert.Equal(SKColors.Transparent.Alpha, bitmap.GetPixel(14, 7).Alpha);
        Assert.Equal(SKColors.Red, bitmap.GetPixel(15, 7));
    }

    // The largest picture of the file counts, together with its place.
    [Theory]
    [InlineData("url(cid:a)", "95 44 16 16", "10 12")]
    [InlineData("url(cid:a) 1 2", "99 48 16 16", "2 4")]
    [InlineData("image-set('cid:a' 2x)", "97.5 47 8 8", "5 6")]
    public void CursorFileContainsHotspot(string value, string expectedArea, string expectedHotspot)
    {
        using var page = CreatePage(value);
        page.Images.Add(File, CreateCursorFile((8, 1, 2), (16, 5, 6)));
        page.UpdateFiles();
        var image = FindImage(page);
        Assert.Equal(expectedArea, DescribeArea(image));
        Assert.Equal(expectedHotspot, DescribeHotspot(image, 2));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(21)]
    public void IncompleteCursorFileIsHarmless(int length)
    {
        Assert.Null(CursorFile.FindHotspot(CreateCursorFile((8, 1, 2)).AsSpan(0, length)));
    }

    [Fact]
    public void SameImageIsEqual()
    {
        using var page = CreatePage("url(cid:a) 3 4");
        page.AddFile(File, "<svg xmlns='http://www.w3.org/2000/svg' width='20' height='10'/>");
        var image = FindImage(page);
        Assert.Equal(image, FindImage(page));

        page.GetElement("a").SetAttribute("style", "cursor: url(cid:a) 4 4, auto");
        page.Draw();
        Assert.NotEqual(image, FindImage(page));
    }

    private static DrawnPage CreatePage(string value, string style = "")
    {
        return new DrawnPage($"<div id=a style=\"cursor: {value}, auto; {style}\">text</div>");
    }

    private static CursorImage? FindImage(DrawnPage page)
    {
        var style = ((ElementStyle)page.GetElement("a").RenderingData!).Style;
        var value = (CssCursorImageValue)((CssListValue)style.User.Cursor!).Values[0];
        return CursorImage.Find(value, style, page.Images);
    }

    private static string? DescribeArea(CursorImage? image)
    {
        return image?.FindArea(new Vector2(100, 50)) is { } area
            ? FormattableString.Invariant($"{area.X} {area.Y} {area.Width} {area.Height}")
            : null;
    }

    private static string? DescribeHotspot(CursorImage? image, float scale)
    {
        return image?.FindHotspot(scale) is { } hotspot
            ? $"{hotspot.X} {hotspot.Y}"
            : null;
    }

    // Each picture is a square with the given length and the place that points at something.
    private static byte[] CreateCursorFile(params ReadOnlySpan<(int Length, int Left, int Top)> pictures)
    {
        const int HeaderLength = 6;
        const int EntryLength = 16;
        const ushort CursorType = 2;
        using var file = new MemoryStream();
        using var data = new MemoryStream();
        Write(file, 0, 2);
        Write(file, CursorType, 2);
        Write(file, pictures.Length, 2);
        foreach (var (length, left, top) in pictures)
        {
            var start = HeaderLength + (EntryLength * pictures.Length) + (int)data.Length;
            var picture = CreatePicture(length);
            data.Write(picture);
            Write(file, length, 1);
            Write(file, length, 1);
            Write(file, 0, 2);
            Write(file, left, 2);
            Write(file, top, 2);
            Write(file, picture.Length, 4);
            Write(file, start, 4);
        }

        data.WriteTo(file);
        return file.ToArray();
    }

    private static byte[] CreatePicture(int length)
    {
        using var bitmap = new SKBitmap(length, length);
        bitmap.Erase(SKColors.Red);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static void Write(MemoryStream file, int number, int byteCount)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, number);
        file.Write(bytes[..byteCount]);
    }
}
