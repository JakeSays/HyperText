using System.Collections.Generic;

namespace HyperText.Dom.Events;

// Finds what a listener may see of an element that some events refer to in addition to their
// target.
internal static class EventRetargeting
{
    // The result is the element itself or a host around it, whose tree also contains the listener.
    public static Element? GetVisibleElement(Element? element, EventTarget? listener)
    {
        if (element is null || element.GetRoot() is not ShadowRoot)
        {
            return element;
        }

        var listenerRoots = new HashSet<Node>();
        var root = (listener as Node)?.GetRoot();
        while (root is not null)
        {
            listenerRoots.Add(root);
            root = (root as ShadowRoot)?.Host?.GetRoot();
        }

        var visible = element;
        while (visible.GetRoot() is ShadowRoot { Host: { } host } shadowRoot && !listenerRoots.Contains(shadowRoot))
        {
            visible = host;
        }

        return visible;
    }
}
