using HyperText.Painting.Fonts;
using HyperText.Style.Environment;

namespace HyperText.Painting.Images;

// What the look of an SVG file depends on, besides its size. The page that contains the file has the same settings.
internal sealed class ImageFileSettings
{
    public StyleEnvironment Environment { get; }

    public FontSettings Fonts { get; }

    public FontRendering FontRendering { get; }

    public RenderingLimits Limits { get; }

    public ImageFileSettings(StyleEnvironment environment, FontSettings fonts, FontRendering fontRendering, RenderingLimits limits)
    {
        Environment = environment;
        Fonts = fonts;
        FontRendering = fontRendering;
        Limits = limits;
    }
}
