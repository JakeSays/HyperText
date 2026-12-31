using HyperText.Layout.Images;
using HyperText.Layout.Text;
using HyperText.Style.Environment;
using HyperText.Style.Images;

namespace HyperText.Layout.Pages;

// What the layout of a page depends on, besides its document and the size of the window. SVG files
// in the page have the same settings.
internal sealed class PageSettings
{
    public FontSource Fonts { get; }

    // The environment does not contain any fonts.
    public StyleEnvironment Environment { get; }

    public string DefaultFontFamily { get; }

    public LayoutEngineHost? Host { get; }

    public LayoutLimits Limits { get; }

    // The formats of images that the application can draw
    public ImageFormats Formats { get; }

    public PageSettings(FontSource fonts, StyleEnvironment environment, string defaultFontFamily, LayoutEngineHost? host, LayoutLimits limits)
        : this(fonts, environment, defaultFontFamily, host, limits, new HostImageFormats(host))
    {
    }

    private PageSettings(
        FontSource fonts,
        StyleEnvironment environment,
        string defaultFontFamily,
        LayoutEngineHost? host,
        LayoutLimits limits,
        ImageFormats formats)
    {
        Fonts = fonts;
        Environment = environment;
        DefaultFontFamily = defaultFontFamily;
        Host = host;
        Limits = limits;
        Formats = formats;
    }

    public PageSettings WithEnvironment(StyleEnvironment environment, string defaultFontFamily)
    {
        return new PageSettings(Fonts, environment, defaultFontFamily, Host, Limits, Formats);
    }
}
