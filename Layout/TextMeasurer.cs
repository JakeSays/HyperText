using System;
using HyperText.Dom;
using HyperText.Layout.Pages;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout;

/// <summary>
/// Measures texts before they are on a page, for example to choose the size of a box around a
/// label. For a whole page, there is the <see cref="LayoutEngine" />.
/// </summary>
/// <remarks>
/// The fonts come from the class <c>FontCollection</c> in the library <c>HyperText.Fonts</c>. Only
/// one thread at a time can use an instance.
/// </remarks>
public sealed class TextMeasurer : IDisposable
{
    private const string UsualFontFamily = "Times New Roman";

    private readonly MeasuredPage _page;

    // The styles belong to elements, so the page contains a single one for them.
    private readonly Element _element;

    /// <summary>Creates an object for measuring.</summary>
    /// <param name="fonts">The fonts. Several objects can share them.</param>
    /// <param name="defaultFontFamily">
    /// The font of text whose style does not define a font that exists.
    /// </param>
    public TextMeasurer(FontSource fonts, string defaultFontFamily = UsualFontFamily)
    {
        // The size of the window only matters for units such as "vw".
        const float WindowWidth = 800;
        const float WindowHeight = 600;
        var document = new Document();
        var root = document.AppendChild(document.CreateElement(HtmlTag.Html));
        var body = root.AppendChild(document.CreateElement(HtmlTag.Body));
        _element = body.AppendChild(document.CreateElement(HtmlTag.Span));
        StyleEngine.PrepareDocument(document);
        var environment = new LayoutOptions().CreateEnvironment(WindowWidth, WindowHeight);
        _page = new MeasuredPage(document, new PageSettings(fonts, environment, defaultFontFamily, null, LayoutLimits.Default));
    }

    /// <summary>Releases the fonts.</summary>
    public void Dispose()
    {
        _page.Dispose();
    }

    /// <summary>Finds the font for a style.</summary>
    /// <param name="style">
    /// Declarations as in a <c>style</c> attribute, for example <c>font: bold 14px Arial</c>. The
    /// properties <c>letter-spacing</c> and <c>word-spacing</c> count as well.
    /// </param>
    /// <returns>The font, which stays valid until this object is disposed.</returns>
    public MeasuredFont FindFont(string style)
    {
        _element.SetAttribute(HtmlAttribute.Style, style);
        return new MeasuredFont(_page.DocumentFonts.Provider, _page.Styles.GetStyle(_element).Style);
    }
}
