using HyperText.Painting.Fonts.Web;

namespace HyperText.Painting.Fonts;

// One of the fonts that a style lists: an installed font, or one of a style sheet.
internal sealed class FontCandidate
{
    private readonly WebFontStore? _store;
    private readonly WebFontRequest? _request;

    // The font, or null while the host still has to deliver its file
    public FontFace? Face { get; }

    public FontAdjustment Adjustment { get; }

    public FontCandidate(FontFace face, FontAdjustment adjustment)
    {
        Face = face;
        Adjustment = adjustment;
    }

    // A font whose file is missing
    public FontCandidate(WebFontStore store, WebFontRequest request, FontAdjustment adjustment)
    {
        _store = store;
        _request = request;
        Adjustment = adjustment;
    }

    // Whether the font is for a character. The file can still lack it.
    public bool IsFor(int character)
    {
        return Adjustment.Characters is null || Adjustment.Characters.Contains(character);
    }

    // The text needs the font, so the host should deliver it.
    public void Request()
    {
        if (_store is not null && _request is not null)
        {
            _store.Request(_request);
        }
    }
}
