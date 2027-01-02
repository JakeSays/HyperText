using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Parsing;

namespace HyperText.Editing.Cleaning;

// Reduces clean content from the clipboard to what belongs into a message: text with its formats,
// lists, tables, images and formulas. The layout of a web page does not work in the middle of a
// text, and form fields do not have any purpose there.
internal sealed class PasteFilter
{
    private const string Display = "display";

    private readonly PasteStyles _styles;

    private PasteFilter(PasteMode mode)
    {
        _styles = new PasteStyles(mode);
    }

    public static void Apply(DocumentFragment content, PasteMode mode)
    {
        WordLists.Create(content);
        var filter = new PasteFilter(mode);
        filter.ReplaceElements(content);
        filter._styles.Apply(content);
        RemoveUselessElements(content);
    }

    private void ReplaceElements(DocumentFragment content)
    {
        foreach (var element in CollectElements(content))
        {
            if (!content.Contains(element))
            {
                // An element around it is gone.
                continue;
            }

            if (IsRemoved(element))
            {
                element.Remove();
            }
            else if (element is ImageElement image)
            {
                ReplaceImage(image);
            }
            else
            {
                Replace(element);
            }
        }
    }

    // All elements, with the inner ones before those around them
    private static List<Element> CollectElements(DocumentFragment content)
    {
        var elements = new List<Element>();
        foreach (var node in content.Descendants)
        {
            if (node is Element element)
            {
                elements.Add(element);
            }
        }

        elements.Reverse();
        return elements;
    }

    private static bool IsRemoved(Element element)
    {
        return element is SvgElement or InputElement or SelectElement or TextAreaElement or MediaElement or CanvasElement
            || element.Tag is HtmlTag.Area or HtmlTag.Datalist or HtmlTag.Map or HtmlTag.Meter or HtmlTag.Progress
            || StyleText.Find(element, Display) is "none";
    }

    // Other programs refer to files on the disk. They only exist there, and their paths would
    // reveal something about the user.
    private static void ReplaceImage(ImageElement image)
    {
        if (HasProtocol(image.GetAttribute(HtmlAttribute.Src), "http:", "https:", "data:", "cid:"))
        {
            return;
        }

        if (image.GetAttribute(HtmlAttribute.Alt) is { Length: > 0 } text)
        {
            image.Parent!.InsertBefore(image.Document.CreateText(text), image);
        }

        image.Remove();
    }

    private static bool HasProtocol(string? uri, params ReadOnlySpan<string> protocols)
    {
        foreach (var protocol in protocols)
        {
            if (uri?.TrimStart().StartsWith(protocol, StringComparison.OrdinalIgnoreCase) is true)
            {
                return true;
            }
        }

        return false;
    }

    // Whether an element belongs to a formula. Its kind decides about the arrangement of its
    // content, so it stays.
    private static bool IsInFormula(Element element)
    {
        var current = element;
        while (current is MathMlElement)
        {
            if (current.Name.LocalName == "math")
            {
                return true;
            }

            current = current.ParentElement;
        }

        return false;
    }

    private void Replace(Element element)
    {
        if (IsInFormula(element))
        {
            return;
        }

        // The display does not stay, so the element has to show whether this is a block.
        var isDisplayedAsBlock = StyleText.Find(element, Display) is "block" or "flex" or "grid" or "table" or "list-item" or "flow-root" or "flow";
        var isDisplayedInLine = StyleText.Find(element, Display) is "inline";
        switch (element.Tag)
        {
            case HtmlTag.A:
                if (isDisplayedAsBlock)
                {
                    StructureEditor.Wrap(element.Document.CreateElement(HtmlTag.Div), [element]);
                }

                if (!HasProtocol(element.GetAttribute(HtmlAttribute.Href), "http:", "https:", "mailto:", "tel:"))
                {
                    StructureEditor.Unwrap(element);
                }

                break;
            case HtmlTag.Listing:
            case HtmlTag.Plaintext:
            case HtmlTag.Xmp:
                BlockEditor.Rename(element, HtmlTag.Pre);
                break;
            case HtmlTag.Div or HtmlTag.P when isDisplayedInLine:
                BlockEditor.Rename(element, HtmlTag.Span);
                break;
            case HtmlTag.Font when _styles.KeepsFonts:
            case HtmlTag.Abbr:
            case HtmlTag.Acronym:
            case HtmlTag.B:
            case HtmlTag.Bdi:
            case HtmlTag.Bdo:
            case HtmlTag.Big:
            case HtmlTag.Blockquote:
            case HtmlTag.Br:
            case HtmlTag.Caption:
            case HtmlTag.Center:
            case HtmlTag.Cite:
            case HtmlTag.Code:
            case HtmlTag.Col:
            case HtmlTag.Colgroup:
            case HtmlTag.Dd:
            case HtmlTag.Del:
            case HtmlTag.Dfn:
            case HtmlTag.Div:
            case HtmlTag.Dl:
            case HtmlTag.Dt:
            case HtmlTag.Em:
            case HtmlTag.H1:
            case HtmlTag.H2:
            case HtmlTag.H3:
            case HtmlTag.H4:
            case HtmlTag.H5:
            case HtmlTag.H6:
            case HtmlTag.Hr:
            case HtmlTag.I:
            case HtmlTag.Ins:
            case HtmlTag.Kbd:
            case HtmlTag.Li:
            case HtmlTag.Mark:
            case HtmlTag.Ol:
            case HtmlTag.P:
            case HtmlTag.Pre:
            case HtmlTag.Q:
            case HtmlTag.Rp:
            case HtmlTag.Rt:
            case HtmlTag.Ruby:
            case HtmlTag.S:
            case HtmlTag.Samp:
            case HtmlTag.Small:
            case HtmlTag.Strike:
            case HtmlTag.Strong:
            case HtmlTag.Sub:
            case HtmlTag.Sup:
            case HtmlTag.Table:
            case HtmlTag.Tbody:
            case HtmlTag.Td:
            case HtmlTag.Tfoot:
            case HtmlTag.Th:
            case HtmlTag.Thead:
            case HtmlTag.Tr:
            case HtmlTag.Tt:
            case HtmlTag.U:
            case HtmlTag.Ul:
            case HtmlTag.Var:
            case HtmlTag.Wbr:
                break;
            default:
                // The names of all other elements do not matter. The style of a "span" can still be
                // important.
                var isBlock = isDisplayedAsBlock || (BlockTags.IsBlock(element) && !isDisplayedInLine) || BlockTags.ContainsBlock(element);
                var tag = isBlock
                    ? HtmlTag.Div
                    : HtmlTag.Span;
                if (element.Tag != tag)
                {
                    BlockEditor.Rename(element, tag);
                }

                break;
        }
    }

    private static bool ContainsOnlyBlocks(Element element)
    {
        var hasBlock = false;
        foreach (var node in element.Children)
        {
            if (node is Element child && BlockTags.IsBlock(child))
            {
                hasBlock = true;
            }
            else if (node is not Text text || !string.IsNullOrWhiteSpace(text.Data))
            {
                return false;
            }
        }

        return hasBlock;
    }

    // Many programs create several elements for each piece of text. Those that do not do anything
    // are left out.
    private static void RemoveUselessElements(DocumentFragment content)
    {
        foreach (var element in CollectElements(content))
        {
            var isUseless = element is SpanElement or FontElement || (element is DivElement && ContainsOnlyBlocks(element));
            if (isUseless && !element.HasAttributes)
            {
                StructureEditor.Unwrap(element);
                continue;
            }

            var isEmpty = element.FirstChild is null
                && element.Tag is HtmlTag.A or HtmlTag.B or HtmlTag.Div or HtmlTag.Em or HtmlTag.Font or HtmlTag.I or HtmlTag.P or HtmlTag.Span or HtmlTag.Strong or HtmlTag.U;
            if (isEmpty)
            {
                element.Remove();
            }
            else if (element is ParagraphElement or DivElement && element.TextContent is "\u00A0" && !BlockTags.ContainsBlock(element))
            {
                // Word uses a space for an empty line, but the caret would be beside it then.
                while (element.FirstChild is { } child)
                {
                    child.Remove();
                }

                element.AppendChild(element.Document.CreateElement(HtmlTag.Br));
            }
        }
    }
}
