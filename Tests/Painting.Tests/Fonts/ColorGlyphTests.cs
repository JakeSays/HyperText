using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using HyperText.Fonts;
using HyperText.Fonts.Colors;
using HyperText.Fonts.Glyphs;
using HyperText.Fonts.Tests;
using HyperText.Layout.Decorations;
using HyperText.Layout.Text;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

public sealed class ColorGlyphTests
{
    private const int Size = 100;

    // A glyph that fills its square with a gradient, from red to green in circles
    private const int Circles = 0xF0505;
    private static readonly SKColor Green = new(0, 128, 0);

    // The colors are those of Chrome, at places of a square with 100 pixels on a white background.
    // The color of the text is green.
    [Theory]

    // Gradients along a line, in circles and around a point
    [InlineData(0xF0100, "10,50 FD0002 | 30,50 BE0041 | 50,50 7E0081 | 50,75 FFFFFF")]
    [InlineData(0xF0501, "10,50 AED7AE | 30,50 FF0303 | 50,50 FFB5B5")]
    [InlineData(0xF0502, "10,50 AED7AE | 30,50 FF0303 | 50,50 B5DAB5")]
    [InlineData(0xF0505, "10,50 FF2F2F | 50,50 99CC99 | 90,50 FF2727")]
    [InlineData(0xF0506, "10,50 FFFFFF | 30,50 0C860C | 90,50 FF0000")]
    [InlineData(0xF0200, "10,50 FFFFFF | 25,25 0302FF | 30,50 F80007")]
    [InlineData(0xF0D00, "10,50 5800A7 | 50,25 5600A9 | 50,50 0505FA")]

    // Turned shapes, and shapes that mix with each other, but not with the background
    [InlineData(0xF0300, "10,50 FFFFFF | 30,50 8080FF | 50,75 FFC04D")]
    [InlineData(0xF0A00, "25,25 FFFFFF | 30,50 000000 | 75,75 FFFFFF")]
    [InlineData(0xF0A04, "10,50 FFFFFF | 25,25 FFDC01 | 50,50 FFDC01 | 75,75 68C7E8")]
    [InlineData(0xF0A10, "25,25 FFDC01 | 50,50 FFDCE8 | 75,75 68C7E8")]

    // The color of the text, and a box that cuts off a part
    [InlineData(0xF0B04, "10,50 AA9900 | 50,25 318700 | 75,75 FFFFFF")]
    [InlineData(0xF0B06, "10,50 008000 | 50,50 008000 | 75,75 FFFFFF")]
    [InlineData(0xF0C01, "10,50 CC4F4F | 50,50 FFFFFF")]
    public void GlyphsHaveTheirColors(int character, string expected)
    {
        using var typeface = LoadFont();
        var colors = new ColorGlyphs(typeface);
        using var font = new SKFont(typeface, Size);
        using var bitmap = Draw(canvas =>
        {
            canvas.Translate(0, Size);
            canvas.Concat(colors.CreateMatrix(font));
            colors.DrawShapes(canvas, typeface.GetGlyph(character), Green);
        });
        AssertColors(bitmap, expected);
    }

    // Skia draws the font itself on some systems.
    [Fact]
    public void PageHasColorsOnAllSystems()
    {
        const string Rule = "@font-face { font-family: web; src: url(gradients.ttf) }";
        using var page = new WebFontPage($"<style>{Rule}</style><p style='font: 100px/100px web; color: green; width: 100px; height: 100px'>&#xF0100;</p>");
        page.AddAll();
        var list = page.Render().DisplayList;
        using var bitmap = Draw(canvas => SkiaPainter.Draw(canvas, list));
        AssertColors(bitmap, "10,30 FD0002 | 30,30 BE0041 | 50,30 7E0081");
    }

    // The screen uses pictures that consist of pixels, and paper the shapes.
    [Fact]
    public void PixelsLookLikeShapes()
    {
        var step = CreateStep(Circles, new SolidFill(PaintColor.Black));
        using var screen = Draw(canvas => SkiaPainter.Draw(canvas, CreateList(step)));
        using var paper = Draw(canvas => SkiaPainter.DrawForPaper(canvas, CreateList(step)));
        using var pattern = Draw(canvas => SkiaPainter.DrawForPicture(canvas, CreateList(step)));
        AssertColors(screen, "10,50 FF2F2F | 50,50 99CC99 | 90,50 FF2727");
        Assert.Equal(paper.Bytes, screen.Bytes);
        Assert.Equal(paper.Bytes, pattern.Bytes);
    }

    [Fact]
    public void TransparentTextHasTransparentColors()
    {
        var step = CreateStep(Circles, new SolidFill(PaintColor.Black.WithAlpha(0.5f)));
        using var screen = Draw(canvas => SkiaPainter.Draw(canvas, CreateList(step)));
        using var paper = Draw(canvas => SkiaPainter.DrawForPaper(canvas, CreateList(step)));
        const string Colors = "10,50 FF9797 | 50,50 CCE5CC | 90,50 FF9393";
        AssertColors(screen, Colors);
        AssertColors(paper, Colors);
    }

    // A shadow has the shape of the glyph, but only its own color.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ShadowHasSingleColor(float blur)
    {
        const string Colors = "20,20 FF8080 | 50,50 FF8080 | 80,80 FF8080";
        var step = CreateStep(Circles, CreateRed(0.5f), blur, true);
        using var screen = Draw(canvas => SkiaPainter.Draw(canvas, CreateList(step)));
        using var paper = Draw(canvas => SkiaPainter.DrawForPaper(canvas, CreateList(step)));
        AssertColors(screen, Colors);
        AssertColors(paper, Colors);
    }

    // The older format of colorful glyphs, which Skia draws on all systems.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ShadowOfOldFormatHasSingleColor(int blur)
    {
        const string Rule = "@font-face { font-family: web; src: url(colors.ttf) }";
        using var page = new WebFontPage($"<style>{Rule}</style><p style='font: 40px/40px web; text-shadow: 50px 0 {blur}px red'>A</p>");
        page.AddAll();
        var list = page.Render().DisplayList;
        using var bitmap = Draw(canvas => SkiaPainter.Draw(canvas, list));
        AssertColors(bitmap, "60,20 FF0000 | 70,20 FF0000 | 80,20 FF0000");
        Assert.NotEqual(SKColors.Red, bitmap.GetPixel(20, 20));
    }

    // The colors would be lost if the font were in the PDF file.
    [Fact]
    public void PdfFileContainsShapes()
    {
        using var stream = new MemoryStream();
        using (var document = SKDocument.CreatePdf(stream))
        {
            var canvas = document.BeginPage(Size, Size);
            SkiaPainter.DrawForPaper(canvas, CreateList(CreateStep(Circles, new SolidFill(PaintColor.Black))));
            document.EndPage();
            document.Close();
        }

        Assert.Contains("/ShadingType", Encoding.Latin1.GetString(stream.ToArray()), StringComparison.Ordinal);
    }

    [Fact]
    public void SkiaDrawsGlyphsWithoutColors()
    {
        var font = CreateFont();
        var plain = CreateBlock(font, 0);
        var colorful = CreateBlock(font, font.Face.Typeface.GetGlyph(Circles));
        Assert.NotNull(plain.Blob);
        Assert.Null(plain.ColorGlyphs);
        Assert.Null(colorful.Blob);
        Assert.NotNull(colorful.ColorGlyphs);
        Assert.Equal(new SKRect(0, -Size, Size, 0), font.FindBoxes(colorful.Glyphs)[0]);
    }

    // Each message can have fonts of its own.
    [Fact]
    public void FontLeavesMemory()
    {
        var reference = CreateAndForgetFont();
        for (var i = 0; i < 5; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(reference.IsAlive);
    }

    // The compiler must not keep the object in a local variable of the test.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndForgetFont()
    {
        var font = CreateFont();
        var step = new GlyphStep(CreateBlock(font, font.Face.Typeface.GetGlyph(Circles)), new Vector2(0, Size), new SolidFill(PaintColor.Black));
        using var bitmap = Draw(canvas => SkiaPainter.Draw(canvas, CreateList(step)));
        return new WeakReference(font.Face.ColorGlyphs);
    }

    private static SKTypeface LoadFont()
    {
        using var data = SKData.CreateCopy(TestFonts.Load(TestFonts.Gradients));
        return SKTypeface.FromData(data);
    }

    // The font uses our own code for the colors on all systems.
    private static SizedFont CreateFont()
    {
        return new SizedFont(new FontFace(LoadFont(), true), Size, new FontAdjustment(false, false), new FeatureSet([], []), FontRendering.Default);
    }

    // A single glyph that starts at zero
    private static GlyphBlock CreateBlock(SizedFont font, ushort glyph)
    {
        var center = font.FindCenter(glyph);
        var mark = new EmphasisMark("", default, font, font.Metrics, glyph, center, GlyphPose.Turned);
        return GlyphBlock.Create(new PlacedMarks(mark, [center.X], 0, 0));
    }

    private static GlyphStep CreateStep(int character, PaintFill fill, float blur = 0, bool isShadow = false)
    {
        var font = CreateFont();
        return new GlyphStep(CreateBlock(font, font.Face.Typeface.GetGlyph(character)), new Vector2(0, Size), fill, 1, null, blur, isShadow);
    }

    private static SolidFill CreateRed(float opacity)
    {
        return new SolidFill(new PaintColor(new Vector3(1, 0, 0), opacity));
    }

    private static DisplayList CreateList(GlyphStep step)
    {
        var builder = new DisplayListBuilder(new RenderingLimits());
        builder.Add(step);
        return builder.Build();
    }

    private static SKBitmap Draw(Action<SKCanvas> draw)
    {
        var bitmap = new SKBitmap(Size, Size);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        draw(canvas);
        canvas.Flush();
        return bitmap;
    }

    // The expected text has a place and a color for each pixel.
    private static void AssertColors(SKBitmap bitmap, string expected)
    {
        const int Tolerance = 8;
        foreach (var part in expected.Split(" | "))
        {
            var words = part.Split(' ', ',');
            var color = bitmap.GetPixel(int.Parse(words[0], CultureInfo.InvariantCulture), int.Parse(words[1], CultureInfo.InvariantCulture));
            var expectedColor = SKColor.Parse(words[2]);
            var isEqual = Math.Abs(color.Red - expectedColor.Red) <= Tolerance
                && Math.Abs(color.Green - expectedColor.Green) <= Tolerance
                && Math.Abs(color.Blue - expectedColor.Blue) <= Tolerance;
            Assert.True(isEqual, $"{part}, but the color is {color}");
        }
    }
}
