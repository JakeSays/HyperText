using System;

namespace HyperText.Style.Environment;

// Everything outside of the document that its style depends on. The defaults are the same as in
// Chromium.
internal sealed class StyleEnvironment
{
    // The font of dialogs, for example for "font: message-box". Its size is that of normal text.
    public const string DialogFontFamily = "Arial";

    private const float DefaultFontSize = 16;
    private const float DefaultMonospaceFontSize = 13;

    // The text of buttons is two points smaller than normal text.
    private const float ControlFontDistance = 8 / 3f;

    // The menus of Windows
    private const float WindowsMenuFontSize = 12;
    private const string WindowsMenuFontFamily = "Segoe UI";

    public MediaEnvironment Media { get; }

    public SystemColors Colors { get; }

    public FontMeasurer Fonts { get; }

    // The size of "font-size: medium" for most fonts, and for "font-family: monospace"
    public float FontSize { get; }

    public float MonospaceFontSize { get; }

    // The font of buttons and similar elements
    public float ControlFontSize { get; }

    public string ControlFontFamily { get; }

    // The font of menus and status bars, for example for "font: menu"
    public float MenuFontSize { get; }

    public string MenuFontFamily { get; }

    // How many pixels of the screen a CSS pixel has. This is the scale factor of the screen,
    // multiplied by the zoom that the user chose. All lengths of a style are in pixels of the
    // screen, so that lines are sharp and text has the right size.
    public float Zoom { get; }

    public StyleEnvironment(
        MediaEnvironment? media = null,
        SystemColors? colors = null,
        FontMeasurer? fonts = null,
        float fontSize = DefaultFontSize,
        float monospaceFontSize = DefaultMonospaceFontSize,
        float? controlFontSize = null,
        string controlFontFamily = DialogFontFamily,
        float? menuFontSize = null,
        string? menuFontFamily = null,
        float zoom = 1)
    {
        var usualMenuFontSize = OperatingSystem.IsWindows()
            ? WindowsMenuFontSize
            : fontSize;
        var usualMenuFontFamily = OperatingSystem.IsWindows()
            ? WindowsMenuFontFamily
            : DialogFontFamily;
        Zoom = zoom;
        Media = media ?? new MediaEnvironment();
        Colors = colors ?? SystemColors.Default;
        Fonts = fonts ?? FontMeasurer.Default;
        FontSize = fontSize;
        MonospaceFontSize = monospaceFontSize;
        ControlFontSize = controlFontSize ?? fontSize - ControlFontDistance;
        ControlFontFamily = controlFontFamily;
        MenuFontSize = menuFontSize ?? usualMenuFontSize;
        MenuFontFamily = menuFontFamily ?? usualMenuFontFamily;
    }

    // The same fonts and colors for another window, such as the one of an SVG file
    public StyleEnvironment WithMedia(MediaEnvironment media, float zoom)
    {
        return new StyleEnvironment(
            media,
            Colors,
            Fonts,
            FontSize,
            MonospaceFontSize,
            ControlFontSize,
            ControlFontFamily,
            MenuFontSize,
            MenuFontFamily,
            zoom);
    }

    // The same settings with other sizes of characters, because the document contains fonts of its
    // own
    public StyleEnvironment WithFonts(FontMeasurer fonts)
    {
        return new StyleEnvironment(
            Media,
            Colors,
            fonts,
            FontSize,
            MonospaceFontSize,
            ControlFontSize,
            ControlFontFamily,
            MenuFontSize,
            MenuFontFamily,
            Zoom);
    }

    // Whether only the conditions of "@media" and the units of the window can have other results.
    public bool HasSameDefaults(StyleEnvironment other)
    {
        return Colors == other.Colors
            && Fonts == other.Fonts
            && FontSize == other.FontSize
            && MonospaceFontSize == other.MonospaceFontSize
            && ControlFontSize == other.ControlFontSize
            && ControlFontFamily == other.ControlFontFamily
            && MenuFontSize == other.MenuFontSize
            && MenuFontFamily == other.MenuFontFamily
            && Zoom == other.Zoom
            && Media.IsDark == other.Media.IsDark
            && Media.PixelRatio == other.Media.PixelRatio;
    }
}
