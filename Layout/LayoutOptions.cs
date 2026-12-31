using System;
using System.Globalization;
using HyperText.Layout.Forms;
using HyperText.Layout.Scrolling;
using HyperText.Style.Environment;

namespace HyperText.Layout;

/// <summary>
/// The settings of the user that a layout depends on. The size of the window comes from the
/// rectangle for the layout.
/// </summary>
public sealed class LayoutOptions
{
    private const double UsualFontSize = 16;
    private const string UsualFontFamily = "Times New Roman";

    /// <summary>
    /// How many pixels of the screen one CSS pixel has. The default is 1. Browsers round borders
    /// and lines to the pixels of the screen, so the places depend on this number.
    /// </summary>
    public double PixelRatio { get; set; } = 1;

    /// <summary>
    /// The size of text whose size the document does not define, in CSS pixels. The default is 16.
    /// </summary>
    public double DefaultFontSize { get; set; } = UsualFontSize;

    /// <summary>
    /// The font of text whose font the document does not define. The default is Times New Roman, as
    /// in browsers.
    /// </summary>
    public string DefaultFontFamily { get; set; } = UsualFontFamily;

    /// <summary>
    /// Whether the user prefers dark colors, for <c>prefers-color-scheme</c> and
    /// <c>light-dark()</c>.
    /// </summary>
    public bool UseDarkColors { get; set; }

    /// <summary>
    /// Whether the user prefers fewer animations, for <c>prefers-reduced-motion</c>.
    /// </summary>
    public bool ReduceMotion { get; set; }

    /// <summary>
    /// CSS rules of the application, or null. The rules of the document are stronger, except for
    /// those with <c>!important</c>.
    /// </summary>
    public string? UserStyleSheet { get; set; }

    /// <summary>
    /// Whether an image that the application has not downloaded has a placeholder instead of the
    /// picture for a broken one. The default is true.
    /// </summary>
    public bool ShowImagePlaceholders { get; set; } = true;

    /// <summary>
    /// The scroll bars of boxes in the document. The default is
    /// <see cref="ScrollbarKind.Standard" />. The window itself never has any, because the layout
    /// covers the whole document.
    /// </summary>
    public ScrollbarKind ScrollBars { get; set; } = ScrollbarKind.Standard;

    /// <summary>
    /// The words that form fields contain in addition to the content of the document. They are in
    /// English, and the culture is that of the current thread.
    /// </summary>
    public FieldTexts FieldTexts { get; set; } = new() { Culture = CultureInfo.CurrentCulture };

    // Later changes of the original do not have an effect on the copy.
    internal LayoutOptions Copy()
    {
        return (LayoutOptions)MemberwiseClone();
    }

    // Throws an exception if one of the numbers is not possible.
    internal void Check()
    {
        if (!double.IsFinite(PixelRatio) || PixelRatio <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(PixelRatio), PixelRatio, "The value has to be larger than zero.");
        }

        if (!double.IsFinite(DefaultFontSize) || DefaultFontSize < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(DefaultFontSize), DefaultFontSize, "The value has to be a number that is not negative.");
        }
    }

    // The settings for a window with this size in CSS pixels. The fonts are missing.
    internal StyleEnvironment CreateEnvironment(float width, float height)
    {
        var media = new MediaEnvironment(width, height, pixelRatio: (float)PixelRatio, isDark: UseDarkColors, hasReducedMotion: ReduceMotion);
        return new StyleEnvironment(media, fontSize: (float)DefaultFontSize, zoom: (float)PixelRatio);
    }
}
