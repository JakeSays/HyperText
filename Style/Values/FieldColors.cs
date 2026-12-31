using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Dom.Elements;
using HyperText.Style.Environment;

namespace HyperText.Style.Values;

// The colors in form fields. Every color of CSS is possible there, and the attributes "alpha" and
// "colorspace" decide about the form of the value.
internal static class FieldColors
{
    private const float ByteMaximum = 255;

    private static readonly CssColor Black = CssColor.CreateFromBytes(0xFF000000);

    // The value of a field does not depend on the theme, so the colors of the system are always
    // those of a light page.
    private static readonly MediaValueContext Context = new(new StyleEnvironment());

    // The value of the field for this text. Everything that is not a color becomes black.
    public static string Format(InputElement field, string text)
    {
        var color = Find(text) ?? Black;
        var alpha = field.AllowsTransparency
            ? FindAlpha(color)
            : 1;
        if (field.ColorSpace is "display-p3")
        {
            return ConvertToDisplayP3(color, alpha).ToString();
        }

        var channels = RoundToBytes(color.ToSrgb());
        if (!field.AllowsTransparency)
        {
            return $"#{(byte)channels.X:x2}{(byte)channels.Y:x2}{(byte)channels.Z:x2}";
        }

        channels /= ByteMaximum;
        return CssColor.Create(CssColorSpace.Srgb, channels.X, channels.Y, channels.Z, alpha).ToString();
    }

    // The result is null if the text is not a color, or if the color depends on an element, as
    // "currentcolor" does.
    public static CssColor? Find(string text)
    {
        var stream = new CssTokenStream(text);
        stream.SkipWhiteSpace();
        var value = new CssValueReader(stream, CssParserContext.Default, CssValueMode.Standard).ReadColor();
        stream.SkipWhiteSpace();
        return value is not null && stream.IsAtEnd
            ? CssColorComputer.FindColor(CssColorComputer.Compute(value, Context), null)
            : null;
    }

    private static CssColor ConvertToDisplayP3(CssColor color, float alpha)
    {
        var channels = color.ToSrgb();

        // Gray has the same numbers in both color spaces, but a conversion is not exact enough.
        if (color.Space is CssColorSpace.DisplayP3 || channels.X != channels.Y || channels.X != channels.Z)
        {
            channels = color.ConvertTo(CssColorSpace.DisplayP3).Channels;
        }

        return CssColor.Create(CssColorSpace.DisplayP3, channels.X, channels.Y, channels.Z, alpha);
    }

    // In browsers, the opacity of "rgb(1, 1, 1, 0.5)" and of "hsl()" is a byte.
    private static float FindAlpha(CssColor color)
    {
        return color is { IsLegacy: true, Space: not CssColorSpace.Hwb }
            ? MathF.Round(color.Alpha * ByteMaximum, MidpointRounding.AwayFromZero) / ByteMaximum
            : color.Alpha;
    }

    private static Vector3 RoundToBytes(Vector3 channels)
    {
        return Vector3.Round(Vector3.Clamp(channels, Vector3.Zero, Vector3.One) * ByteMaximum, MidpointRounding.AwayFromZero);
    }
}
