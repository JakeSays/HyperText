namespace HyperText.Painting.Fonts.Web;

// A font that a document needs, and that the host has not delivered yet.
internal sealed class WebFontRequest
{
    // The address as it is in the style sheet
    public string Text { get; }

    // The absolute address
    public string Address { get; }

    public WebFontRequest(string text, string address)
    {
        Text = text;
        Address = address;
    }
}
