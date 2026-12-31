using System.Globalization;
using HyperText.Dom.Events;
using HyperText.Dom.Uris;

namespace HyperText.Dom.Elements;

/// <remarks>
/// The properties for the parts of the URI are empty if the URI is missing or not valid. Setting
/// them does nothing then.
/// </remarks>
public abstract partial class HyperlinkElement
{
    /// <summary>
    /// The absolute URI from the <c>href</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Href
    {
        get => GetUri(HtmlAttribute.Href);
        set => SetAttribute(HtmlAttribute.Href, value);
    }

    // If the URI is missing, a click also counts for the label around the element. Browsers differ
    // from the standard here.
    internal override bool HasActivationBehavior => HasAttribute(HtmlAttribute.Href);

    internal override void Activate(Event activatingEvent)
    {
        if (FindLinkUri() is not { } uri)
        {
            return;
        }

        // The server needs the place in such an image.
        if (activatingEvent is MouseEvent { OriginalTarget: ImageElement { IsServerSideMap: true } } click)
        {
            var place = string.Create(CultureInfo.InvariantCulture, $"?{(int)click.OffsetX},{(int)click.OffsetY}");
            uri = WebUri.Parse(uri.Href + place) ?? uri;
        }

        OpenLink(uri, GetAttribute(HtmlAttribute.Target));
    }
}
