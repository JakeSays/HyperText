using System.Drawing;
using System.Globalization;
using HyperText.Layout.Forms;
using HyperText.Layout.Scrolling;
using HyperText.Style;

namespace HyperText.Painting;

/// <summary>
/// The window and the settings of the user that the look of a document depends on.
/// </summary>
public sealed class DocumentRenderOptions : DocumentStyleOptions
{
    /// <summary>
    /// The color behind the document, where neither the document nor one of its elements has a
    /// background. With <see cref="Color.Transparent" />, a picture of the document is transparent
    /// there. If it is null, which is the default, the color is that of browsers: white, or a dark
    /// one if the document has a design for dark colors and uses it.
    /// </summary>
    public Color? Background { get; set; }

    /// <summary>
    /// The font for the word <c>system-ui</c>. If it is null, which is the default, this is the
    /// font of the operating system.
    /// </summary>
    public string? SystemFontFamily { get; set; }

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
    /// What happens with a document that does not have a design for dark colors if
    /// <see cref="DocumentStyleOptions.UseDarkColors" /> is true. The default is
    /// <see cref="UnsupportedDarkMode.ShowAsDesigned" />.
    /// </summary>
    public UnsupportedDarkMode UnsupportedDarkMode { get; set; }

    /// <summary>
    /// The color that replaces white with <see cref="UnsupportedDarkMode.Recolor" />.
    /// </summary>
    public Color DarkBackground { get; set; } = Color.FromArgb(0x1F, 0x1F, 0x1F);

    /// <summary>
    /// The color that replaces black with <see cref="UnsupportedDarkMode.Recolor" />.
    /// </summary>
    public Color DarkText { get; set; } = Color.FromArgb(0xE8, 0xE8, 0xE8);

    /// <summary>
    /// The words that form fields contain in addition to the content of the document. They are in
    /// English, and the culture is that of the current thread.
    /// </summary>
    public FieldTexts FieldTexts { get; set; } = new() { Culture = CultureInfo.CurrentCulture };

    // Later changes of the original do not have an effect on the copy.
    internal DocumentRenderOptions Copy()
    {
        return (DocumentRenderOptions)MemberwiseClone();
    }
}
