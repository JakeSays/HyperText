using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace HyperText.Editing.Formats;

/// <summary>The font of new text.</summary>
public sealed class TextFormat
{
    /// <summary>
    /// The font, or several of them, separated by commas. The first one that the computer of the reader has is used. Null leaves the
    /// choice to the mail program of the reader.
    /// </summary>
    public string? Font { get; }

    /// <summary>The size in points, or null for that of the reader.</summary>
    public double? Size { get; }

    /// <summary>The color, or null for that of the reader.</summary>
    public Color? Color { get; }

    /// <summary>Creates the format.</summary>
    /// <param name="font">The font, or null.</param>
    /// <param name="size">The size in points, or null.</param>
    /// <param name="color">The color, or null.</param>
    public TextFormat(string? font = null, double? size = null, Color? color = null)
    {
        if (size is { } points)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(points, nameof(size));
        }

        Font = font;
        Size = size;
        Color = color;
    }

    internal void AddTo(Dictionary<InheritedFormat, string> formats)
    {
        if (Font is not null)
        {
            formats[InheritedFormat.Font] = Font;
        }

        if (Size is { } size)
        {
            formats[InheritedFormat.Size] = size.ToString(CultureInfo.InvariantCulture) + "pt";
        }

        if (Color is { } color)
        {
            formats[InheritedFormat.Color] = ColorText.Format(color);
        }
    }
}
