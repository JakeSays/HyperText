using System;
using System.Drawing;
using HyperText.Painting.Display;

namespace HyperText.Ui.Common.Html;

// Converts the colors of the page for the controls of the application.
internal static class PaintColorConverter
{
    private const float ByteMaximum = 255;

    public static Color Convert(PaintColor color)
    {
        var channels = color.Channels;
        return Color.FromArgb(ToByte(color.Alpha), ToByte(channels.X), ToByte(channels.Y), ToByte(channels.Z));
    }

    private static byte ToByte(float value)
    {
        return (byte)MathF.Round(Math.Clamp(value, 0, 1) * ByteMaximum);
    }
}
