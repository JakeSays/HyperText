namespace HyperText.Dom.Elements;

// Content that is only visible on demand: that of closed details, and elements with the attribute
// "hidden=until-found"
internal static class HiddenContent
{
    // Makes everything around an element visible, for example because a link leads to it. The
    // result is true if the document has changed.
    public static bool Reveal(Element target)
    {
        var isChanged = false;
        for (Node? node = target; node is not null; node = node.GetComposedParent())
        {
            if (node is HtmlElement { Hidden: HiddenState.UntilFound } hiddenElement)
            {
                hiddenElement.RemoveAttribute(HtmlAttribute.Hidden);
                isChanged = true;
            }

            var isTitle = node is HtmlElement { IsDetailsSummary: true };
            if (!isTitle && node.GetComposedParent() is DetailsElement { IsOpen: false } details)
            {
                details.IsOpen = true;
                isChanged = true;
            }
        }

        return isChanged;
    }
}
