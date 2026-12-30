using HyperText.Dom.Events;

namespace HyperText.Dom.Svg;

public sealed partial class SvgAnchorElement
{
    private const string ShowAttribute = "show";
    private const string NewWindowKeyword = "new";

    internal override bool HasActivationBehavior => LinkText is not null;

    internal override void Activate(Event activatingEvent)
    {
        if (FindLinkAddress() is not { } address)
        {
            return;
        }

        // Old images choose a new window with an attribute of the XLink standard.
        var opensNewWindow = Target is "" && GetAttributeWithNamespace(NamespaceAddresses.XLink, ShowAttribute) is NewWindowKeyword;
        var windowName = opensNewWindow
            ? Element.NewWindowName
            : GetAttribute(HtmlAttribute.Target);
        OpenLink(address, windowName);
    }
}
