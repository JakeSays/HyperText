using HyperText.Dom;

namespace HyperText.Editing.Content;

// Distinguishes blocks from parts of a line by their names. This is for content that does not have
// styles yet.
internal static class BlockTags
{
    public static bool IsBlock(Element element)
    {
        return element.Tag is HtmlTag.Address
            or HtmlTag.Article
            or HtmlTag.Aside
            or HtmlTag.Blockquote
            or HtmlTag.Center
            or HtmlTag.Dd
            or HtmlTag.Details
            or HtmlTag.Dialog
            or HtmlTag.Dir
            or HtmlTag.Div
            or HtmlTag.Dl
            or HtmlTag.Dt
            or HtmlTag.Fieldset
            or HtmlTag.Figcaption
            or HtmlTag.Figure
            or HtmlTag.Footer
            or HtmlTag.Form
            or HtmlTag.H1
            or HtmlTag.H2
            or HtmlTag.H3
            or HtmlTag.H4
            or HtmlTag.H5
            or HtmlTag.H6
            or HtmlTag.Header
            or HtmlTag.Hgroup
            or HtmlTag.Hr
            or HtmlTag.Legend
            or HtmlTag.Li
            or HtmlTag.Listing
            or HtmlTag.Main
            or HtmlTag.Menu
            or HtmlTag.Nav
            or HtmlTag.Ol
            or HtmlTag.P
            or HtmlTag.Pre
            or HtmlTag.Search
            or HtmlTag.Section
            or HtmlTag.Summary
            or HtmlTag.Table
            or HtmlTag.Ul;
    }

    public static bool ContainsBlock(ContainerNode container)
    {
        foreach (var node in container.Descendants)
        {
            if (node is Element element && IsBlock(element))
            {
                return true;
            }
        }

        return false;
    }
}
