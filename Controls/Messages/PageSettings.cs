using System;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Fonts;
using Std.Html.Style.Environment;

namespace Std.Html.Controls.Messages;

// Everything outside of the message that its appearance depends on.
internal sealed class PageSettings : IEquatable<PageSettings>
{
    // The size of the control and of the visible part of the window, in units of Avalonia
    public double Width { get; }

    public double WindowHeight { get; }

    // How many pixels of the screen belong to one unit
    public double Scaling { get; }

    public double Zoom { get; }

    public ColorScheme ColorScheme { get; }

    public FontSettings Fonts { get; }

    public double FontSize { get; }

    // How letters look on this screen
    public FontRendering FontRendering { get; }

    // The place for the layout, in pixels of the screen. The page decides about its height itself.
    public PhysicalSize LayoutSize => new(LayoutUnit.FromPixels((float)Math.Round(Width * Scaling)), LayoutUnit.Zero);

    // The background of a short message fills all of the visible part.
    public PhysicalSize PaintSize => new(LayoutSize.Width, LayoutUnit.FromPixels((float)Math.Ceiling(WindowHeight * Scaling)));

    public PageSettings(
        double width,
        double windowHeight,
        double scaling,
        double zoom,
        ColorScheme colorScheme,
        FontSettings fonts,
        double fontSize)
    {
        Width = width;
        WindowHeight = windowHeight;
        Scaling = scaling;
        Zoom = zoom;
        ColorScheme = colorScheme;
        Fonts = fonts;
        FontSize = fontSize;
        FontRendering = FontRendering.Default.Adapt((float)scaling);
    }

    // The measurer has to belong to the same fonts. A new one makes the style engine start again.
    public StyleEnvironment CreateEnvironment(FontMeasurer measurer)
    {
        var pixelRatio = (float)(Scaling * Zoom);
        var media = new MediaEnvironment(
            (float)(Width / Zoom),
            (float)(WindowHeight / Zoom),
            pixelRatio: pixelRatio,
            isDark: ColorScheme is ColorScheme.Dark);
        return new StyleEnvironment(media, null, measurer, (float)FontSize, zoom: pixelRatio);
    }

    public bool Equals(PageSettings? other)
    {
        return other is not null
            && Width == other.Width
            && WindowHeight == other.WindowHeight
            && Scaling == other.Scaling
            && Zoom == other.Zoom
            && ColorScheme == other.ColorScheme
            && Fonts.Equals(other.Fonts)
            && FontSize == other.FontSize;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as PageSettings);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Width, WindowHeight, Scaling, Zoom, ColorScheme, Fonts, FontSize);
    }
}
