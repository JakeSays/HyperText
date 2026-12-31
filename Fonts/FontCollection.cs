using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Fonts.Web;
using HyperText.Layout;
using HyperText.Layout.Text;
using HyperText.Style.Environment;

namespace HyperText.Fonts;

/// <summary>
/// The fonts for one or more objects of <see cref="LayoutEngine" />: those that are installed, and
/// files of the application.
/// </summary>
/// <remarks>
/// <para>
/// Several documents can share a collection, also if they have different threads. The search for a
/// font is slow, and its result stays in the collection.
/// </para>
/// <para>
/// An application adds all files and changes all families before it creates the first engine. Later
/// changes only have an effect on new engines.
/// </para>
/// </remarks>
public sealed class FontCollection : FontSource
{
    private readonly bool _includesInstalled;
    private ImmutableArray<AddedFont> _addedFonts = [];
    private FontLibrary _library;

    /// <summary>
    /// The font for the name <c>serif</c>. The default is that of Chrome, and so are the defaults
    /// of all other families.
    /// </summary>
    public string SerifFamily { get; set; } = FindDefault(CssValueKeyword.Serif);

    /// <summary>The font for the name <c>sans-serif</c>.</summary>
    public string SansSerifFamily { get; set; } = FindDefault(CssValueKeyword.SansSerif);

    /// <summary>The font for the name <c>monospace</c>.</summary>
    public string MonospaceFamily { get; set; } = FindDefault(CssValueKeyword.Monospace);

    /// <summary>The font for the name <c>cursive</c>.</summary>
    public string CursiveFamily { get; set; } = FindDefault(CssValueKeyword.Cursive);

    /// <summary>The font for the name <c>fantasy</c>.</summary>
    public string FantasyFamily { get; set; } = FindDefault(CssValueKeyword.Fantasy);

    /// <summary>The font for the name <c>math</c>, which formulas use.</summary>
    public string MathFamily { get; set; } = FindDefault(CssValueKeyword.Math);

    /// <summary>
    /// The font for the name <c>system-ui</c>. The default is the font of the operating system.
    /// </summary>
    public string SystemFamily { get; set; } = new FontSettings().SystemInterface;

    /// <summary>Creates a collection.</summary>
    /// <param name="includeInstalled">
    /// Whether the installed fonts of the system are in the collection. The default is true.
    /// Otherwise, the layout only depends on the files of the application, so it is the same on
    /// every computer.
    /// </param>
    public FontCollection(bool includeInstalled = true)
    {
        _includesInstalled = includeInstalled;
        _library = includeInstalled
            ? FontLibrary.Shared
            : new FontLibrary(new AddedFonts([], null));
    }

    /// <summary>
    /// Adds the fonts of a file. For the text of a document, a style sheet has to contain the name
    /// of the family, or one of the properties of this class. If a character is missing in the
    /// fonts of the style sheet, the collection first looks for it in the added files.
    /// </summary>
    /// <param name="file">
    /// The bytes of a TrueType, OpenType, WOFF or WOFF2 file. They must not change after this.
    /// </param>
    /// <returns>
    /// The names of the families in the file. Nearly all files contain a single one. The result is
    /// empty if the file is damaged or does not contain a font.
    /// </returns>
    public ImmutableArray<string> AddFile(ReadOnlyMemory<byte> file)
    {
        var fonts = AddedFont.Read(file);
        if (fonts.IsEmpty)
        {
            return [];
        }

        _addedFonts = _addedFonts.AddRange(fonts);
        var installed = _includesInstalled
            ? SystemFonts.Create()
            : null;
        _library = new FontLibrary(new AddedFonts(_addedFonts, installed));
        var families = ImmutableArray.CreateBuilder<string>();
        foreach (var font in fonts)
        {
            if (!families.Contains(font.Family))
            {
                families.Add(font.Family);
            }
        }

        return families.DrainToImmutable();
    }

    internal override DocumentFonts CreateFonts(Document document, StyleEnvironment environment, string defaultFamily, LayoutLimits limits)
    {
        var settings = new FontSettings(
            defaultFamily,
            SerifFamily,
            SansSerifFamily,
            MonospaceFamily,
            CursiveFamily,
            FantasyFamily,
            MathFamily,
            SystemFamily);
        var rendering = FontRendering.Default.Adapt(environment.Media.PixelRatio);
        var library = _library;
        return new SkiaDocumentFonts(
            document,
            environment.WithFonts(new SkiaFontMeasurer(settings, rendering, library)),
            settings,
            rendering,
            new WebFontStore(limits.MaximumFontSize, limits.MaximumFontVariantCount),
            library,
            limits.MaximumCachedTextLength);
    }

    private static string FindDefault(CssValueKeyword name)
    {
        return DefaultFonts.Find(FontScript.Common, name)[0];
    }
}
