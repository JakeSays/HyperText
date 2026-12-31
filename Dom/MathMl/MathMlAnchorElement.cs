using HyperText.Dom.Events;

namespace HyperText.Dom.MathMl;

public sealed partial class MathMlAnchorElement
{
    /// <summary>
    /// The absolute URI from the <c>href</c> attribute, or its text if that is not a URI.
    /// </summary>
    public string Href
    {
        get => GetUri(HtmlAttribute.Href);
        set => SetAttribute(HtmlAttribute.Href, value);
    }

    internal override bool HasActivationBehavior => HasAttribute(HtmlAttribute.Href);

    internal override void Activate(Event activatingEvent)
    {
        if (FindLinkUri() is { } uri)
        {
            OpenLink(uri, GetAttribute(HtmlAttribute.Target));
        }
    }
}
