using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Layout.Boxes;
using Std.Html.Style;

namespace Std.Html.Layout.Positions;

// Copies the selected part of a page together with its look, for the clipboard. The copy does not need the style sheets of the
// page, and does not contain anything that is hidden.
internal sealed class SelectedContentBuilder
{
    // The copy is not inside of the elements around the selection, so it needs what they pass on to their content.
    private static readonly ImmutableArray<CssPropertyId> InheritedProperties =
    [
        CssPropertyId.Color,
        CssPropertyId.Direction,
        CssPropertyId.FontFamily,
        CssPropertyId.FontSize,
        CssPropertyId.FontStyle,
        CssPropertyId.FontVariantCaps,
        CssPropertyId.FontWeight,
        CssPropertyId.LetterSpacing,
        CssPropertyId.LineHeight,
        CssPropertyId.TextAlign,
        CssPropertyId.TextTransform,
        CssPropertyId.TextWrapMode,
        CssPropertyId.WhiteSpaceCollapse,
        CssPropertyId.WordSpacing,
    ];

    private readonly PageSelection _selection;
    private readonly PageText _text;
    private readonly StyleInliner _inliner;
    private readonly Document _document;

    private bool _hasBlocks;

    private SelectedContentBuilder(PageSelection selection, StyleEngine styles)
    {
        _selection = selection;
        _text = selection.Text;
        _document = _text.Document;
        _inliner = new StyleInliner(styles);
    }

    // An element with a copy of the selected content, or null if nothing is selected. It is not in the tree of the document.
    public static Element? Build(PageSelection selection, StyleEngine styles)
    {
        return selection.Shrink() is { } range
            ? new SelectedContentBuilder(range, styles).Build()
            : null;
    }

    private Element? Build()
    {
        var startNode = _text.Parts[_selection.Start.Part].Node;
        var endNode = _text.Parts[_selection.End.Part].Node;
        if (FindCommonElement(startNode, endNode) is not { } root)
        {
            return null;
        }

        var outerElement = root;
        var content = _document.CreateFragment();
        if (FindOuterElement(root) is { } container)
        {
            AppendCopy(container, content);
            outerElement = container.GetComposedParent() as Element ?? root;
        }
        else
        {
            AppendChildren(root, content);
        }

        // Several texts need an element for their common look. A block is only allowed in another block.
        var wrapper = _document.CreateElement(_hasBlocks ? HtmlTag.Div : HtmlTag.Span);
        if (outerElement.RenderingData is ElementStyle { Style: var style } && StyleInliner.FindInheritedStyleText(style, InheritedProperties) is { } text)
        {
            wrapper.SetAttribute(HtmlAttribute.Style, text);
        }

        wrapper.AppendChild(content);
        return wrapper;
    }

    // The innermost element around both nodes
    private static Element? FindCommonElement(Node first, Node second)
    {
        var ancestor = first.GetComposedParent();
        while (ancestor is not null)
        {
            if (ancestor is Element element && element.ContainsWithShadows(second))
            {
                return element;
            }

            ancestor = ancestor.GetComposedParent();
        }

        return null;
    }

    // Some content only makes sense together with an element around it: rows with their table, items with their list, and a text
    // with its link.
    private static Element? FindOuterElement(Element root)
    {
        switch (root)
        {
            case { Tag: HtmlTag.Tr or HtmlTag.Tbody or HtmlTag.Thead or HtmlTag.Tfoot }:
                var ancestor = root.GetComposedParent();
                while (ancestor is not null and not TableElement)
                {
                    ancestor = ancestor.GetComposedParent();
                }

                return ancestor as TableElement;
            case { Tag: HtmlTag.Table or HtmlTag.Ul or HtmlTag.Ol or HtmlTag.Dl }:
                return root;
            default:
                Node? parent = root;
                while (parent is Element { RenderingData: ElementStyle { Style.Box.Display.IsInline: true } })
                {
                    if (parent is AnchorElement link)
                    {
                        return link;
                    }

                    parent = parent.GetComposedParent();
                }

                return null;
        }
    }

    private void AppendChildren(Node node, ContainerNode target)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var child in node.ComposedChildren)
        {
            AppendCopy(child, target);
        }
    }

    private void AppendCopy(Node node, ContainerNode target)
    {
        if (!IsSelected(node))
        {
            return;
        }

        var box = _text.FindBox(node);
        switch (node)
        {
            case Dom.Text text when box is not null && box.Style.User.UserSelect is not CssValueKeyword.None:
                AppendText(text, target);
                break;
            case Element element:
                var isTransparent = element.RenderingData is ElementStyle { Style.Box.Display.IsContents: true };
                if ((box is null && !isTransparent) || element is ScriptElement or StyleElement)
                {
                    break;
                }

                if (box is { Style.User.UserSelect: CssValueKeyword.None })
                {
                    // Parts of the content can still be selectable.
                    AppendChildren(element, target);
                    break;
                }

                _hasBlocks |= box is LayoutBox { IsInlineLevel: false };
                var copy = CopyElement(element);
                AppendChildren(element, copy);
                target.AppendChild(copy);
                break;
        }
    }

    // Whether a part of the node is in the selection. Empty elements between the ends count as well.
    private bool IsSelected(Node node)
    {
        var parts = _text.FindParts(node);
        return parts.IsEmpty
            ? parts.Start > _selection.Start.Part && parts.Start <= _selection.End.Part
            : parts.Start <= _selection.End.Part && parts.End > _selection.Start.Part;
    }

    private void AppendText(Dom.Text text, ContainerNode target)
    {
        var range = _selection.FindNodeRange(_text.FindParts(text).Start);
        var end = Math.Min(range.End, text.Length);
        if (range.Start < end)
        {
            target.AppendChild(_document.CreateText(text.Data[range.Start..end]));
        }
    }

    // The copy only keeps attributes that have a meaning outside of the page.
    private Element CopyElement(Element element)
    {
        const string EventPrefix = "on";
        var copy = _document.CreateElement(element.Name);
        foreach (var attribute in element.Attributes.Entries)
        {
            var name = attribute.Name;
            switch (name.Attribute)
            {
                case HtmlAttribute.Class:
                case HtmlAttribute.Id:
                case HtmlAttribute.Style:
                case HtmlAttribute.Slot:
                case HtmlAttribute.Srcset:
                case HtmlAttribute.Sizes:
                    break;
                case HtmlAttribute.Href:
                case HtmlAttribute.Src:
                case HtmlAttribute.Background:
                case HtmlAttribute.Cite:
                case HtmlAttribute.Poster:
                    copy.SetAttribute(name, _document.ResolveAddress(attribute.Value)?.Href ?? attribute.Value);
                    break;
                default:
                    if (!name.LocalName.StartsWith(EventPrefix, StringComparison.Ordinal))
                    {
                        copy.SetAttribute(name, attribute.Value);
                    }

                    break;
            }
        }

        if (_inliner.FindStyleText(element) is { } style)
        {
            copy.SetAttribute(HtmlAttribute.Style, style);
        }

        return copy;
    }
}
