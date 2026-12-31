using System;
using System.Drawing;
using System.Globalization;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;

namespace HyperText.Editing.Formats;

// Converts colors between the form of the host and the one in a message.
internal static class ColorText
{
    private const float ByteMaximum = 255;

    // Mail programs understand the form with six digits everywhere. Only a translucent color needs
    // the other one.
    public static string Format(Color color)
    {
        const int AlphaDigits = 3;
        if (color.A == byte.MaxValue)
        {
            return $"#{color.R:x2}{color.G:x2}{color.B:x2}";
        }

        var alpha = MathF.Round(color.A / ByteMaximum, AlphaDigits).ToString(CultureInfo.InvariantCulture);
        return $"rgba({color.R}, {color.G}, {color.B}, {alpha})";
    }

    // The result is null if the text is not a color.
    public static Color? Parse(string? text)
    {
        return text is not null && CssValueText.Parse(CssPropertyId.Color, text) is CssColorValue value
            ? Create(value.Color)
            : null;
    }

    private static Color Create(CssColor color)
    {
        var channels = color.ToSrgb();
        return Color.FromArgb(ToByte(color.Alpha), ToByte(channels.X), ToByte(channels.Y), ToByte(channels.Z));
    }

    private static byte ToByte(float value)
    {
        return (byte)MathF.Round(Math.Clamp(value, 0, 1) * ByteMaximum);
    }
}
