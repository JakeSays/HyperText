using System.Globalization;
using HyperText.Dom.Addresses;
using HyperText.Dom.Events;

namespace HyperText.Dom.Elements;

/// <remarks>
/// The properties for the parts of the address are empty if the address is missing or not valid. Setting them does nothing
/// then.
/// </remarks>
public abstract partial class HyperlinkElement
{
    /// <summary>The absolute address from the <c>href</c> attribute, or its text if that is not an address.</summary>
    public string Href
    {
        get => GetAddress(HtmlAttribute.Href);
        set => SetAttribute(HtmlAttribute.Href, value);
    }

    // If the address is missing, a click also counts for the label around the element. Browsers differ from the standard here.
    internal override bool HasActivationBehavior => HasAttribute(HtmlAttribute.Href);

    internal override void Activate(Event activatingEvent)
    {
        if (FindLinkAddress() is not { } address)
        {
            return;
        }

        // The server needs the place in such an image.
        if (activatingEvent is MouseEvent { OriginalTarget: ImageElement { IsServerSideMap: true } } click)
        {
            var place = string.Create(CultureInfo.InvariantCulture, $"?{(int)click.OffsetX},{(int)click.OffsetY}");
            address = WebAddress.Parse(address.Href + place) ?? address;
        }

        OpenLink(address, GetAttribute(HtmlAttribute.Target));
    }
}
