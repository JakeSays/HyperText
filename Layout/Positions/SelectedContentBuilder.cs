using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Positions;

// Copies the selected part of a page together with its look, for the clipboard. The copy does not
// need the style sheets of the page, and does not contain anything that is hidden.
internal sealed class SelectedContentBuilder
{
    // The copy is not inside of the elements around the selection, so it needs what they pass on to
    // their content.
    private static readonly ImmutableArray<CssPropertyId> TextProperties =
    [
        CssPropertyId.Color,
        CssPropertyId.FontFamily,
        CssPropertyId.FontSize,
        CssPropertyId.FontStyle,
        CssPropertyId.FontVariantCaps,
        CssPropertyId.FontWeight,
        CssPropertyId.LetterSpacing,
        CssPropertyId.TextTransform,
        CssPropertyId.TextWrapMode,
        CssPropertyId.WhiteSpaceCollapse,
        CssPropertyId.WordSpacing,
    ];

    // The same for whole blocks. A part of a line gets these properties from its new paragraph.
    private static readonly ImmutableArray<CssPropertyId> BlockProperties =
    [
        .. TextProperties,
        CssPropertyId.Direction,
        CssPropertyId.LineHeight,
        CssPropertyId.TextAlign,
    ];

    // A copy of an SVG image leaves out the elements of these kinds.
    private const string ScriptName = "script";
    private const string StyleName = "style";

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

    // An element with a copy of the selected content, or null if nothing is selected. It is not in
    // the tree of the document.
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

        // Several texts need an element for their common look. A block is only allowed in another
        // block.
        var tag = _hasBlocks
            ? HtmlTag.Div
            : HtmlTag.Span;
        var properties = _hasBlocks
            ? BlockProperties
            : TextProperties;
        var wrapper = _document.CreateElement(tag);
        if (outerElement.RenderingData is ElementStyle { Style: var style } && StyleInliner.FindInheritedStyleText(style, properties) is { } text)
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

    // Some content only makes sense together with an element around it: rows with their table,
    // items with their list, and a text with its link. The lines and the background of a text also
    // come from the elements around it, and are not inherited.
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
                Element? outermost = null;
                Node? parent = root;
                while (parent is Element { RenderingData: ElementStyle { Style.Box.Display.IsInline: true } } element)
                {
                    outermost = element;
                    parent = parent.GetComposedParent();
                }

                return outermost;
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

        var box = _text.FindTextNode(node);
        switch (node)
        {
            case Dom.Text text when box is { Style.IsSelectable: true }:
                AppendText(text, target);
                break;
            case SvgRootElement when box is LayoutReplaced { Style.IsSelectable: true } && IsCompletelySelected(node):
                target.AppendChild(CopyDrawing((Element)node));
                break;
            case SvgForeignObjectElement:
                AppendChildren(node, target);
                break;
            case SvgElement:
                AppendDrawnText(node, target);
                break;
            case Element element:
                var isTransparent = element.RenderingData is ElementStyle { Style.Box.Display.IsContents: true };
                if ((box is null && !isTransparent) || element is ScriptElement or StyleElement)
                {
                    break;
                }

                if (box is { Style.IsSelectable: false })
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

    // Whether a part of the node is in the selection. Empty elements between the ends count as
    // well.
    private bool IsSelected(Node node)
    {
        if (_selection.IsExcluded(node))
        {
            return false;
        }

        var parts = _text.FindParts(node);
        return parts.IsEmpty
            ? parts.Start > _selection.Start.Part && parts.Start <= _selection.End.Part
            : parts.Start <= _selection.End.Part && parts.End > _selection.Start.Part;
    }

    private bool IsCompletelySelected(Node node)
    {
        var parts = _text.FindParts(node);
        var last = parts.End - 1;
        return (_selection.Start.Part < parts.Start || (_selection.Start.Part == parts.Start && _selection.Start.Offset == 0))
            && (_selection.End.Part > last || (_selection.End.Part == last && _selection.End.Offset >= _text.Parts[last].Length));
    }

    // Copies an SVG image with everything in it. Its elements can refer to each other, so they keep
    // their names.
    private Element CopyDrawing(Element element)
    {
        var copy = CopyElement(element, true);
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return copy;
        }

        foreach (var child in element.Children)
        {
            switch (child)
            {
                case ScriptElement or StyleElement or SvgElement { Name.LocalName: ScriptName or StyleName }:
                    break;
                case Element childElement:
                    copy.AppendChild(CopyDrawing(childElement));
                    break;
                case Dom.Text text:
                    copy.AppendChild(_document.CreateText(text.Data));
                    break;
            }
        }

        return copy;
    }

    // The user has only selected some words of an SVG image. Each text becomes a line of its own.
    private void AppendDrawnText(Node node, ContainerNode target)
    {
        if (node is not SvgTextElement)
        {
            AppendChildren(node, target);
            return;
        }

        var line = _document.CreateElement(HtmlTag.Div);
        AppendChildren(node, line);
        if (line.FirstChild is not null)
        {
            target.AppendChild(line);
            _hasBlocks = true;
        }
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

    // The copy only keeps attributes that have a meaning outside of the page. In an SVG image,
    // other elements can refer to the name of an element.
    private Element CopyElement(Element element, bool isInDrawing = false)
    {
        const string EventPrefix = "on";
        var copy = _document.CreateElement(element.Name);
        foreach (var attribute in element.Attributes.Entries)
        {
            var name = attribute.Name;
            switch (name.Attribute)
            {
                case HtmlAttribute.Id when isInDrawing:
                case HtmlAttribute.Href when isInDrawing && attribute.Value.StartsWith('#'):
                    copy.SetAttribute(name, attribute.Value);
                    break;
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
                case HtmlAttribute.Data when element is ObjectElement:
                case HtmlAttribute.Poster:
                    copy.SetAttribute(name, _document.ResolveUri(attribute.Value)?.Href ?? attribute.Value);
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
