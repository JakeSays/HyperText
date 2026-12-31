namespace HyperText.Layout.Placements;

/// <summary>What an item of <see cref="PageLayout.DrawingOrder" /> is.</summary>
public enum DrawingItemKind
{
    /// <summary>
    /// The background of the root element or of the <c>body</c>, which fills the whole page.
    /// <see cref="DrawingItem.Box" /> contains the area.
    /// </summary>
    PageBackground,

    /// <summary>
    /// The shadows, the background and the border of <see cref="DrawingItem.Box" />.
    /// <see cref="DrawingItem.Parts" /> contains those that belong to the item.
    /// </summary>
    Box,

    /// <summary>
    /// A form field with the look of the browser, which <see cref="BoxPlacement.Control" />
    /// describes. The application draws all of it.
    /// </summary>
    Control,

    /// <summary>
    /// The symbol of a form field whose background and border are usual ones, for example the arrow
    /// of a list.
    /// </summary>
    ControlSymbol,

    /// <summary>
    /// The image that fills <see cref="BoxPlacement.ContentBounds" /> of
    /// <see cref="DrawingItem.Box" />.
    /// </summary>
    Image,

    /// <summary>
    /// The small picture for an image that is not available. The application draws a picture of its
    /// own into <see cref="BoxPlacement.ContentBounds" />.
    /// </summary>
    BrokenImage,

    /// <summary>
    /// The small picture in the placeholder of an image that the application has not downloaded.
    /// </summary>
    ImagePlaceholder,

    /// <summary>
    /// The glyphs of <see cref="DrawingItem.Text" />, together with its shadows, its decorations
    /// and its emphasis marks.
    /// </summary>
    Text,

    /// <summary>The line of <see cref="DrawingItem.Rule" />.</summary>
    Rule,

    /// <summary>
    /// The shape of <see cref="DrawingItem.Shape" /> in an SVG image, with the values of
    /// <c>fill</c> and <c>stroke</c>.
    /// </summary>
    Shape,

    /// <summary>
    /// The bullet of a list item or the triangle of a <c>summary</c> element. The color of the text
    /// fills the path of <see cref="DrawingItem.Shape" />.
    /// </summary>
    Symbol,

    /// <summary>The scroll bar of <see cref="DrawingItem.ScrollBar" />.</summary>
    ScrollBar,

    /// <summary>
    /// The corner between two scroll bars, with the look of the browser.
    /// <see cref="DrawingItem.Box" /> contains the area.
    /// </summary>
    ScrollCorner,

    /// <summary>
    /// The corner where the user could change the size of a box, with the look of the browser.
    /// <see cref="DrawingItem.Box" /> contains the area.
    /// </summary>
    Resizer,

    /// <summary>The outline of <see cref="DrawingItem.Outline" />.</summary>
    Outline,

    /// <summary>
    /// The start of <see cref="DrawingItem.Group" />, which applies to all items until the end of
    /// the same group.
    /// </summary>
    GroupStart,

    /// <summary>The end of <see cref="DrawingItem.Group" />.</summary>
    GroupEnd,
}
