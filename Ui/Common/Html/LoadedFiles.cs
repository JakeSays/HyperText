using HyperText.Fonts.Web;
using HyperText.Painting.Images;
using HyperText.Style.Rules;

namespace HyperText.Ui.Common.Html;

// The images, style sheets and fonts of a document, for another version of the same document. The
// host does not have to deliver them again.
internal sealed class LoadedFiles
{
    private readonly ImageStore _images;
    private readonly WebFontStore _fonts;
    private readonly StyleSheetStore _sheets;

    // The host can still add a style sheet to the document while another thread prepares the next
    // version, so this copies the list. The other two stores are safe for this.
    public LoadedFiles(LoadedDocument document)
    {
        _images = document.Images;
        _fonts = document.Fonts;
        _sheets = new StyleSheetStore(document.Styles.ParserContext);
        _sheets.Copy(document.Styles.ExternalSheets);
    }

    public void CopyTo(LoadedDocument document)
    {
        document.Fonts.CopyFiles(_fonts);
        document.Images.CopyImages(_images);
        document.Styles.ExternalSheets.Copy(_sheets);
    }
}
