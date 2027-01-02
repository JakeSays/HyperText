using System;
using HyperText.Fonts;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Recoloring;
using HyperText.Style.Environment;

namespace HyperText.Ui.Common.Html;

// Everything outside the message that its appearance depends on.
internal sealed class PageSettings : IEquatable<PageSettings>
{
    // The size of the control and of the visible part of the window, in units of Avalonia
    public double Width { get; }

    public double WindowHeight { get; }

    // How many pixels of the screen belong to one unit
    public double Scaling { get; }

    public double Zoom { get; }

    // Whether messages with a dark design use it.
    public bool IsDark { get; }

    // The colors for messages that lack a dark design, or null if they keep their own colors.
    public DarkPalette? DarkPalette { get; }

    public FontSettings Fonts { get; }

    public double FontSize { get; }

    // The rules that the host adds to every message, or null
    public string? StyleSheet { get; }

    // How letters look on this screen
    public FontRendering FontRendering { get; }

    // The place for the layout, in pixels of the screen. The page decides about its height itself.
    public PhysicalSize LayoutSize => new(LayoutUnit.FromPixels((float)Math.Round(Width * Scaling)), LayoutUnit.Zero);

    // The background of a short message fills all of the visible part.
    public PhysicalSize PaintSize => new(LayoutSize.Width, LayoutUnit.FromPixels((float)Math.Ceiling(WindowHeight * Scaling)));

    // Whether the animations of style sheets play. Otherwise, the message looks as if they were
    // finished.
    public bool PlaysAnimations { get; }

    // How often they repeat at most, or null if the style sheet decides
    public int? AnimationLoopCount { get; }

    // The look of the scroll bars of boxes in the message
    public ScrollbarKind ScrollbarKind { get; }

    // Whether the user can fill out forms.
    public bool InputEnabled { get; }

    // The words in form fields
    public FieldTexts FieldTexts { get; }

    // Whether images that the host has not downloaded have a placeholder.
    public bool HasImagePlaceholders { get; }

    // Whether the message can replace the mouse pointer by an image.
    public bool UsesCustomCursors { get; }

    public PageSettings(
        double width,
        double windowHeight,
        double scaling,
        double zoom,
        bool isDark,
        DarkPalette? darkPalette,
        FontSettings fonts,
        double fontSize,
        string? styleSheet,
        bool playsAnimations,
        int? animationLoopCount,
        ScrollbarKind scrollbarKind,
        bool inputEnabled,
        FieldTexts fieldTexts,
        bool hasImagePlaceholders,
        bool usesCustomCursors)
    {
        HasImagePlaceholders = hasImagePlaceholders;
        UsesCustomCursors = usesCustomCursors;
        ScrollbarKind = scrollbarKind;
        InputEnabled = inputEnabled;
        FieldTexts = fieldTexts;
        PlaysAnimations = playsAnimations;
        AnimationLoopCount = animationLoopCount;
        Width = width;
        WindowHeight = windowHeight;
        Scaling = scaling;
        Zoom = zoom;
        IsDark = isDark;
        DarkPalette = darkPalette;
        Fonts = fonts;
        FontSize = fontSize;
        StyleSheet = styleSheet;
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
            isDark: IsDark,
            hasReducedMotion: !PlaysAnimations);
        return new StyleEnvironment(media, null, measurer, (float)FontSize, zoom: pixelRatio);
    }

    public bool Equals(PageSettings? other)
    {
        return other is not null
            && Width == other.Width
            && WindowHeight == other.WindowHeight
            && HasSameLook(other);
    }

    // Whether only the size of the window can be different.
    public bool HasSameLook(PageSettings other)
    {
        return Scaling == other.Scaling
            && Zoom == other.Zoom
            && IsDark == other.IsDark
            && Equals(DarkPalette, other.DarkPalette)
            && Fonts.Equals(other.Fonts)
            && FontSize == other.FontSize
            && StyleSheet == other.StyleSheet
            && PlaysAnimations == other.PlaysAnimations
            && AnimationLoopCount == other.AnimationLoopCount
            && ScrollbarKind == other.ScrollbarKind
            && InputEnabled == other.InputEnabled
            && FieldTexts == other.FieldTexts
            && HasImagePlaceholders == other.HasImagePlaceholders
            && UsesCustomCursors == other.UsesCustomCursors;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as PageSettings);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(
            Width,
            WindowHeight,
            Scaling,
            Zoom,
            IsDark,
            HashCode.Combine(DarkPalette, Fonts, StyleSheet),
            FontSize,
            HashCode.Combine(PlaysAnimations, AnimationLoopCount, ScrollbarKind, InputEnabled, FieldTexts, HasImagePlaceholders, UsesCustomCursors));
    }
}
