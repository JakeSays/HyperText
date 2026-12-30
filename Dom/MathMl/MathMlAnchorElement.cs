using HyperText.Dom.Events;

namespace HyperText.Dom.MathMl;

public sealed partial class MathMlAnchorElement
{
    /// <summary>The absolute address from the <c>href</c> attribute, or its text if that is not an address.</summary>
    public string Href
    {
        get => GetAddress(HtmlAttribute.Href);
        set => SetAttribute(HtmlAttribute.Href, value);
    }

    internal override bool HasActivationBehavior => HasAttribute(HtmlAttribute.Href);

    internal override void Activate(Event activatingEvent)
    {
        if (FindLinkAddress() is { } address)
        {
            OpenLink(address, GetAttribute(HtmlAttribute.Target));
        }
    }
}
