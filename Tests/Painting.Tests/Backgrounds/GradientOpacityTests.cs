using System;
using System.Linq;
using System.Numerics;
using HyperText.Css.Values;
using HyperText.Layout.Gradients;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using HyperText.Painting.Tests.Boxes;
using HyperText.Style;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Backgrounds;

// Text can flow around the visible part of a gradient, so the layout calculates its opacity itself.
// The numbers have to be those of the drawn gradient.
public sealed class GradientOpacityTests
{
    private const int Size = 50;

    [Theory]
    [InlineData("linear-gradient(black, transparent)")]
    [InlineData("linear-gradient(30deg, black 20%, transparent 60%, rgb(0 0 0 / 50%))")]
    [InlineData("linear-gradient(to top left, transparent 50%, black 50%)")]
    [InlineData("linear-gradient(90deg, black, 80%, transparent)")]
    [InlineData("repeating-linear-gradient(50deg, black 0 5px, transparent 5px 20px)")]
    [InlineData("repeating-linear-gradient(-10deg, black, transparent 17px)")]
    [InlineData("radial-gradient(black, transparent)")]
    [InlineData("radial-gradient(circle 20px at 10px 15px, black 50%, transparent 50%)")]
    [InlineData("radial-gradient(ellipse 40px 15px at 20px 30px, transparent, black)")]
    [InlineData("repeating-radial-gradient(circle 13px at 25px 25px, black, transparent)")]
    [InlineData("radial-gradient(circle 0 at 25px 25px, black, transparent)")]
    [InlineData("linear-gradient(90deg, black 0, transparent 0)")]
    [InlineData("linear-gradient(90deg, black 100%, transparent 100%)")]
    [InlineData("conic-gradient(black, transparent)")]
    [InlineData("conic-gradient(from 40deg at 30% 70%, black 25%, transparent 0 50%, black 0)")]
    [InlineData("repeating-conic-gradient(from 10deg, black 0 20deg, transparent 0 40deg)")]
    [InlineData("conic-gradient(blue 150%, transparent 150%)")]
    [InlineData("linear-gradient(in oklch longer hue, red, rgb(0 0 255 / 0%))")]
    public void OpacityIsThatOfPicture(string text)
    {
        // The table that Skia uses for the colors is less exact.
        const int Tolerance = 4;
        using var page = new DrawnPage($"<div id=a style='background: {text}'></div>");
        var style = ((ElementStyle)page.GetElement("a").RenderingData!).Style;
        var value = (CssGradientValue)BackgroundLayer.Create(style.Background).Single().Image;
        var gradient = GradientFactory.Create(value, style, new Vector2(Size));
        using var bitmap = new SKBitmap(Size, Size);
        using (var canvas = new SKCanvas(bitmap))
        {
            var fill = GradientFills.Create(gradient);
            using var shader = fill is SolidFill
                ? null
                : SkiaShaders.Create(fill, default);
            using var paint = new SKPaint { Shader = shader };
            if (fill is SolidFill solid)
            {
                paint.ColorF = solid.Color.ToSkia();
            }

            canvas.Clear();
            canvas.DrawRect(0, 0, Size, Size, paint);
        }

        var otherCount = 0;
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                const float HalfPixel = 0.5f;
                var opacity = gradient.FindOpacity(new Vector2(x + HalfPixel, y + HalfPixel));
                if (Math.Abs((opacity * byte.MaxValue) - bitmap.GetPixel(x, y).Alpha) > Tolerance)
                {
                    otherCount++;
                }
            }
        }

        // Exactly at a hard transition, the rounding decides.
        const int MaximumCount = Size;
        Assert.InRange(otherCount, 0, MaximumCount);
    }
}
