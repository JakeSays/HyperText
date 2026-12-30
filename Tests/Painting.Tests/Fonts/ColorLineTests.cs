using HyperText.Painting.Fonts.Colors;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// Gradients whose numbers are unusual. A font from a message can contain anything.
public sealed class ColorLineTests
{
    private const int Size = 100;
    private const int Middle = 50;

    private static readonly SKColor[] RedAndBlue = [SKColors.Red, SKColors.Blue];

    [Fact]
    public void SomeGradientsAreInvisible()
    {
        Assert.Null(ColorLine.Create([], [], SKShaderTileMode.Clamp));
        Assert.Null(ColorLine.Create(RedAndBlue, [0.5f, 0.5f], SKShaderTileMode.Repeat));
        Assert.NotNull(ColorLine.Create(RedAndBlue, [0.5f, 0.5f], SKShaderTileMode.Clamp));
        Assert.NotNull(ColorLine.Create([SKColors.Red], [0], SKShaderTileMode.Clamp));
        var line = CreateLine(SKShaderTileMode.Repeat, 0, 1);
        Assert.Null(line.CreateRadialShader(default, -5, default, -5));
        Assert.Null(line.CreateSweepShader(default, 90, 90));
    }

    // The colors start and end outside of the line in the font.
    [Theory]
    [InlineData(0, 1, 10, 230, 25)]
    [InlineData(0, 1, 90, 25, 230)]
    [InlineData(0.5f, 1, 40, 255, 0)]
    [InlineData(0.5f, 1, 75, 128, 128)]
    [InlineData(-1, 1, 1, 128, 128)]
    [InlineData(1, 0, 10, 25, 230)]
    public void OffsetsCanBeAnywhere(float first, float last, int x, int red, int blue)
    {
        var line = CreateLine(SKShaderTileMode.Clamp, first, last);
        AssertColor(line.CreateLinearShader(default, new SKPoint(Size, 0), new SKPoint(0, Size)), x, Middle, red, blue);
    }

    // The third point turns the direction of the colors.
    [Fact]
    public void ThirdPointTurnsGradient()
    {
        var line = CreateLine(SKShaderTileMode.Clamp, 0, 1);
        var end = new SKPoint(Size, 0);
        AssertColor(line.CreateLinearShader(default, end, new SKPoint(Size, Size)), Middle, 0, 128, 128);
        AssertColor(line.CreateLinearShader(default, end, new SKPoint(Size, Size)), 0, Middle, 255, 0);

        // Everything has the first color if the direction is not clear.
        AssertColor(line.CreateLinearShader(default, end, end), Size - 1, Middle, 255, 0);
        AssertColor(line.CreateLinearShader(default, default, end), Size - 1, Middle, 255, 0);
    }

    // A circle with a negative radius is not visible, but the colors between it and the other circle still are.
    [Theory]
    [InlineData(-50, 50, Middle, 128, 128)]
    [InlineData(-50, 50, 99, 0, 255)]
    [InlineData(50, -50, Middle, 128, 128)]
    [InlineData(50, -50, 99, 255, 0)]
    public void RadiusCanBeNegative(float startRadius, float endRadius, int x, int red, int blue)
    {
        var line = CreateLine(SKShaderTileMode.Clamp, 0, 1);
        var center = new SKPoint(Middle, Middle);
        AssertColor(line.CreateRadialShader(center, startRadius, center, endRadius), x, Middle, red, blue);
    }

    // With repeated colors, both circles become larger by the same number of repetitions.
    [Fact]
    public void RepeatedCirclesCanBeNegative()
    {
        var center = new SKPoint(0, Middle);
        AssertColor(CreateLine(SKShaderTileMode.Repeat, 0, 1).CreateRadialShader(center, -40, center, -20), 25, Middle, 191, 64);
        AssertColor(CreateLine(SKShaderTileMode.Mirror, 0, 1).CreateRadialShader(center, -40, center, -20), 25, Middle, 64, 191);
    }

    // The angles start at the right side and grow downward here, because the test does not flip the vertical axis.
    [Theory]
    [InlineData(0, 180, 128, 128)]
    [InlineData(180, 0, 128, 128)]
    [InlineData(0, 90, 0, 255)]
    [InlineData(90, 0, 255, 0)]
    [InlineData(45, 45, 0, 255)]
    public void SweepCanGoBackward(float start, float end, int red, int blue)
    {
        var line = CreateLine(SKShaderTileMode.Clamp, 0, 1);
        AssertColor(line.CreateSweepShader(new SKPoint(Middle, Middle), start, end), Middle, Size - 1, red, blue);
    }

    private static ColorLine CreateLine(SKShaderTileMode tileMode, float first, float last)
    {
        return ColorLine.Create(RedAndBlue, [first, last], tileMode)!;
    }

    private static void AssertColor(SKShader? shader, int x, int y, int red, int blue)
    {
        const int Tolerance = 6;
        Assert.NotNull(shader);
        using var bitmap = new SKBitmap(Size, Size);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint();
        paint.Shader = shader;
        canvas.DrawPaint(paint);
        canvas.Flush();
        shader.Dispose();
        var color = bitmap.GetPixel(x, y);
        Assert.InRange(color.Red, red - Tolerance, red + Tolerance);
        Assert.InRange(color.Blue, blue - Tolerance, blue + Tolerance);
    }
}
