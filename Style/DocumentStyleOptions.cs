using System;
using HyperText.Style.Environment;

namespace HyperText.Style;

/// <summary>
/// The window and the settings of the user that the styles of a document depend on.
/// </summary>
public class DocumentStyleOptions
{
    private const double DefaultWidth = 800;
    private const double DefaultHeight = 600;
    private const double UsualFontSize = 16;
    private const string UsualFontFamily = "Times New Roman";

    /// <summary>
    /// The width of the window in CSS pixels, for <c>@media</c> rules and units such as <c>vw</c>.
    /// The default is 800.
    /// </summary>
    public double Width { get; set; } = DefaultWidth;

    /// <summary>The height of the window in CSS pixels. The default is 600.</summary>
    public double Height { get; set; } = DefaultHeight;

    /// <summary>
    /// How many pixels of the screen one CSS pixel has, for the media feature <c>resolution</c>.
    /// The default is 1.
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
    /// Whether the rules for paper apply, such as those of <c>@media print</c>, instead of the
    /// rules for the screen.
    /// </summary>
    public bool UsePrintStyles { get; set; }

    /// <summary>
    /// Whether the user prefers fewer animations, for <c>prefers-reduced-motion</c>.
    /// </summary>
    public bool ReduceMotion { get; set; }

    /// <summary>
    /// CSS rules of the application, or null. The rules of the document are stronger, except for
    /// those with <c>!important</c>.
    /// </summary>
    public string? UserStyleSheet { get; set; }

    // Throws an exception if one of the numbers is not possible.
    internal MediaEnvironment CreateMedia()
    {
        Check(Width, nameof(Width));
        Check(Height, nameof(Height));
        Check(PixelRatio, nameof(PixelRatio));
        Check(DefaultFontSize, nameof(DefaultFontSize));
        return new MediaEnvironment(
            (float)Width,
            (float)Height,
            pixelRatio: (float)PixelRatio,
            isDark: UseDarkColors,
            isPrint: UsePrintStyles,
            hasReducedMotion: ReduceMotion);

        static void Check(double value, string name)
        {
            if (!double.IsFinite(value) || value < 0)
            {
                throw new ArgumentOutOfRangeException(name, value, "The value has to be a number that is not negative.");
            }
        }
    }
}
