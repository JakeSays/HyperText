using System;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Forms;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Lists;
using Std.Html.Layout.Styles;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

// Creates the boxes for the elements and texts of a document.
internal sealed partial class LayoutTreeBuilder
{
    private const string LineBreak = "\n";
    private const string BreakOpportunity = "\u200B";

    private readonly LayoutTree _tree;

    // Whether the elements remember their boxes for the next tree.
    private readonly bool _keepsBoxes;

    // Whether boxes of the last tree can become a part of this one.
    private readonly bool _reusesBoxes;

    // The number of shadow trees around the current place. Their elements do not notice when the content of a slot changes.
    private int _shadowDepth;

    public bool HasReusedBoxes { get; private set; }

    // Whether a text contains the number of a counter, which depends on everything before it.
    public bool HasCounterTexts { get; private set; }

    public LayoutTreeBuilder(LayoutTree tree, bool keepsBoxes = false, bool reusesBoxes = false)
    {
        _tree = tree;
        _keepsBoxes = keepsBoxes;
        _reusesBoxes = reusesBoxes;
    }

    public void Build()
    {
        var context = new AttachContext(_tree.Root);
        foreach (var child in _tree.Document.ComposedChildren)
        {
            if (child is Element element)
            {
                AddElement(element, context);
            }
        }
    }

    // Creates the boxes for HTML inside of an SVG image. The result is null if the element is not displayed as a box.
    public LayoutBox? BuildForeignObject(SvgForeignObjectElement element)
    {
        if (element.RenderingData is not ElementStyle elementStyle || CreateNode(element, elementStyle.Style, null) is not LayoutBox box)
        {
            return null;
        }

        if (box is LayoutContainer container)
        {
            AddContent(element, elementStyle, new AttachContext(container));
        }

        return box;
    }

    private static bool ContainsOnlySpaces(string text)
    {
        return text.AsSpan().IndexOfAnyExcept(" \t\n\v\f\r") < 0;
    }

    private static bool EndsWithSpace(LayoutText text)
    {
        return text.Text is [.., ' ' or '\t' or '\n' or '\r' or '\f'];
    }

    // Spaces between blocks do not have a box, or else they would result in empty lines.
    private static bool IsNeeded(string text, ComputedStyle style, AttachContext context)
    {
        if (text.Length == 0)
        {
            return false;
        }

        if (!ContainsOnlySpaces(text))
        {
            return true;
        }

        var previous = context.Previous;
        if (context.Container is LayoutBox
            {
                Kind: LayoutBoxKind.Table
                    or LayoutBoxKind.TableRow
                    or LayoutBoxKind.TableSection
                    or LayoutBoxKind.TableColumn
                    or LayoutBoxKind.TableColumnGroup
                    or LayoutBoxKind.Flex
                    or LayoutBoxKind.Grid,
            })
        {
            return previous is LayoutText text1 && (style.PreservesBreaks || !EndsWithSpace(text1));
        }

        if (style.PreservesBreaks)
        {
            return true;
        }

        return previous switch
        {
            null => context.Container is LayoutInline,
            LayoutText previousText => !EndsWithSpace(previousText),
            _ => previous.IsInlineLevel,
        };
    }

    private void AddElement(Element element, AttachContext context)
    {
        if (element.RenderingData is not ElementStyle elementStyle || elementStyle.Style.Box.Display.IsNone)
        {
            return;
        }

        if (element is SvgElement and not SvgRootElement)
        {
            // A shape needs an image around it.
            return;
        }

        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        _tree.CancellationToken.ThrowIfCancellationRequested();
        var style = elementStyle.Style;
        if (style.Box.Display.IsContents)
        {
            AddContent(element, elementStyle, context);
            return;
        }

        if (element is HtmlElement { Tag: HtmlTag.Html } && element == _tree.Document.DocumentElement)
        {
            // The body decides about the direction of the page, and the root element cannot have another one.
            style = _tree.Styles.CreateWithDirection(style, _tree.Root.Style.Direction);
        }

        if (FindUnchangedNode(element, elementStyle, out var itemNumber) is { } unchangedNode)
        {
            HasReusedBoxes = true;
            unchangedNode.Parent = context.Container;
            Attach(unchangedNode, context);
            return;
        }

        var quoteDepth = _quoteDepth;
        var quotationMarkCount = _quotationMarkCount;
        var node = FindEmptiedInline(elementStyle) ?? CreateNode(element, style);
        node.Parent = context.Container;
        var isImage = element is ImageElement or InputElement { FieldKind: FieldKind.Image };
        var isCompleteField = !isImage && node is LayoutBlock block && AddFieldContent(element, elementStyle, block);
        var hasContent = !isCompleteField
            && !isImage
            && node is LayoutContainer and not LayoutReplaced and not LayoutTableColumn { IsGroup: false };
        if (hasContent && style.Box.Display.IsListItem)
        {
            itemNumber ??= _listNumbers.AddItem(element, style);
        }

        int? itemStep = itemNumber is null
            ? null
            : ListNumbers.GetItemStep(element);
        var origin = new CounterOrigin(element, null);
        _counters.Enter(origin, style, itemStep);
        if (hasContent)
        {
            var container = node is LayoutFieldset fieldset
                ? fieldset.Content
                : (LayoutContainer)node;
            var contentContext = new AttachContext(container);
            if (itemNumber is { } number)
            {
                AddMarker(element, elementStyle, number, container is LayoutInline, contentContext);
            }

            AddContent(element, elementStyle, contentContext);
        }

        _counters.Leave(origin, style);
        if (_keepsBoxes && _shadowDepth == 0 && !_listNumbers.ContainsOuterItems(element))
        {
            elementStyle.LayoutData = new KeptNode(node, itemNumber, _quotationMarkCount != quotationMarkCount, quoteDepth, _quoteDepth);
        }

        Attach(node, context);
    }

    // What the last tree has for an element
    private KeptNode? FindKeptNode(ElementStyle style)
    {
        return _reusesBoxes && style.LayoutData is KeptNode kept && kept.Node.Tree == _tree
            ? kept
            : null;
    }

    // The box, text or inline element from the last tree, or null if something changed. An item gets its number in any case.
    private LayoutNode? FindUnchangedNode(Element element, ElementStyle style, out int? itemNumber)
    {
        itemNumber = null;
        if (FindKeptNode(style) is not { IsOutdated: false } kept)
        {
            return null;
        }

        if (kept.ItemNumber is not null)
        {
            itemNumber = _listNumbers.AddItem(element, style.Style);
        }

        // The file for an image can depend on the elements before it, and so does the role of a "legend".
        var dependsOnSiblings = element is ImageElement { Parent: PictureElement } or HtmlElement { Tag: HtmlTag.Legend };
        var hasSameQuotes = !kept.HasQuotationMarks || kept.QuoteDepthBefore == _quoteDepth;
        if (dependsOnSiblings || !hasSameQuotes || itemNumber != kept.ItemNumber)
        {
            return null;
        }

        if (kept.HasQuotationMarks)
        {
            // An element around this one has to know about the marks, too.
            _quotationMarkCount++;
            _quoteDepth = kept.QuoteDepthAfter;
        }

        return kept.Node;
    }

    // An inline element stays the same object even if its content changes, because the unchanged lines still refer to it. The new
    // content follows.
    private LayoutInline? FindEmptiedInline(ElementStyle style)
    {
        if (FindKeptNode(style)?.Node is not LayoutInline inline)
        {
            return null;
        }

        inline.Children.Clear();
        return inline;
    }

    private static void Attach(LayoutNode node, AttachContext context)
    {
        if (context.Container.Parent is LayoutFieldset parent && parent.Content == context.Container && parent.AcceptsLegend(node))
        {
            parent.SetLegend((LayoutBox)node);
            return;
        }

        context.Add(node);
    }

    private void AddContent(Element element, ElementStyle style, AttachContext context)
    {
        if (element.ShadowRoot is not null)
        {
            _shadowDepth++;
        }

        AddGeneratedContent(element, style, CssPseudoElement.Before, context);
        if (element is DetailsElement details)
        {
            AddDetails(details, style.Style, context);
        }
        else
        {
            foreach (var child in element.ComposedChildren)
            {
                AddChild(child, style.Style, context);
            }
        }

        AddGeneratedContent(element, style, CssPseudoElement.After, context);
        if (element.ShadowRoot is not null)
        {
            _shadowDepth--;
        }
    }

    private void AddChild(Node child, ComputedStyle style, AttachContext context)
    {
        switch (child)
        {
            case Element childElement:
                AddElement(childElement, context);
                break;
            case Dom.Text text:
                AddText(text, style, context);
                break;
        }
    }

    // The summary is always the first part. The rest is only there if the element is open.
    private void AddDetails(DetailsElement details, ComputedStyle style, AttachContext context)
    {
        Node? summary = null;
        foreach (var child in details.ComposedChildren)
        {
            if (child is HtmlElement { Tag: HtmlTag.Summary })
            {
                summary = child;
                break;
            }
        }

        if (summary is null)
        {
            AddDefaultSummary(details, style, context);
        }
        else
        {
            AddChild(summary, style, context);
        }

        if (!details.IsOpen)
        {
            return;
        }

        var contentStyle = (details.RenderingData as ElementStyle)?.FindPseudoElement(CssPseudoElement.DetailsContent)
            ?? _tree.CreateAnonymousStyle(style, StyleDisplay.Block);
        var content = new LayoutBlock(_tree, details, contentStyle, LayoutBoxKind.Block, CssPseudoElement.DetailsContent)
        {
            Parent = context.Container,
        };
        var contentContext = new AttachContext(content);
        foreach (var child in details.ComposedChildren)
        {
            if (child != summary)
            {
                AddChild(child, style, contentContext);
            }
        }

        context.Add(content);
    }

    private void AddText(Dom.Text text, ComputedStyle style, AttachContext context)
    {
        if (!IsNeeded(text.Data, style, context))
        {
            return;
        }

        var containerStyle = context.Container.Style;
        var isInherited = ReferenceEquals(style.Text, containerStyle.Text)
            && ReferenceEquals(style.Font, containerStyle.Font)
            && ReferenceEquals(style.List, containerStyle.List);
        if (isInherited)
        {
            context.Add(CreateText(text, containerStyle));
            return;
        }

        // The element around the text does not have a box, because of "display: contents". An anonymous one has its style.
        var wrapper = new LayoutInline(_tree, null, _tree.CreateAnonymousStyle(style, StyleDisplay.Inline));
        var node = new LayoutText(_tree, text, wrapper.Style, text.Data);
        wrapper.Add(node);
        context.Add(wrapper);
    }

    // Uses the object from the last tree if it has the right style.
    private LayoutText CreateText(Dom.Text text, ComputedStyle style)
    {
        if (_reusesBoxes && text.RenderingData is KeptText { Node: var keptNode } && keptNode.Tree == _tree && keptNode.Style == style)
        {
            keptNode.Text = text.Data;
            return keptNode;
        }

        var node = new LayoutText(_tree, text, style, text.Data);
        if (_keepsBoxes)
        {
            text.RenderingData = new KeptText(node);
        }

        return node;
    }

    private LayoutNode CreateNode(Element element, ComputedStyle style)
    {
        switch (element)
        {
            case ImageElement:
            case InputElement { FieldKind: FieldKind.Image }:
                return CreateImage(element, style);
            case SvgRootElement svg:
                return new LayoutReplaced(_tree, element, style, SvgContent.Create(_tree.Engine, svg, style));
            case CanvasElement or InlineFrameElement:
                return new LayoutReplaced(_tree, element, style, _tree.Images.FindContent(element));
            case FieldSetElement:
                return new LayoutFieldset(_tree, element, style);
            case HtmlElement { Tag: HtmlTag.Br }:
                return new LayoutText(_tree, element, style, LineBreak, LayoutTextKind.LineBreak);
            case HtmlElement { Tag: HtmlTag.Wbr }:
                return new LayoutText(_tree, element, style, BreakOpportunity, LayoutTextKind.BreakOpportunity);
            default:
                return CreateField(element, style) ?? CreateNode(element, style, null);
        }
    }

    private LayoutBox CreateImage(Element image, ComputedStyle style)
    {
        if (image.HasAttribute(HtmlAttribute.Srcset) || image.Parent is PictureElement)
        {
            _tree.AddAdaptiveImage(image);
        }

        var content = _tree.Images.FindContent(image);
        var hasSource = !string.IsNullOrEmpty(image.GetAttribute(HtmlAttribute.Src)) || image.HasAttribute(HtmlAttribute.Srcset);
        var isUnavailable = content == ReplacedContent.Unavailable
            || (content is null && !hasSource && image is ImageElement && !string.IsNullOrEmpty(MissingImage.FindText(image, _tree.Texts)));
        return isUnavailable
            ? MissingImage.Create(_tree, image, style)
            : new LayoutReplaced(_tree, image, style, content ?? ReplacedContent.Missing);
    }

    private LayoutNode CreateNode(Element element, ComputedStyle style, CssPseudoElement? pseudoElement)
    {
        var display = style.Box.Display;
        switch (display.Outside)
        {
            case CssValueKeyword.TableCaption:
                return new LayoutBlock(_tree, element, style, LayoutBoxKind.TableCaption, pseudoElement);
            case CssValueKeyword.TableColumnGroup:
                return new LayoutTableColumn(_tree, element, style, LayoutBoxKind.TableColumnGroup, FindSpan(element), pseudoElement);
            case CssValueKeyword.TableColumn:
                return new LayoutTableColumn(_tree, element, style, LayoutBoxKind.TableColumn, FindSpan(element), pseudoElement);
            case CssValueKeyword.TableHeaderGroup:
            case CssValueKeyword.TableRowGroup:
            case CssValueKeyword.TableFooterGroup:
                return new LayoutTableSection(_tree, element, style, pseudoElement);
            case CssValueKeyword.TableRow:
                return new LayoutTableRow(_tree, element, style, pseudoElement);
            case CssValueKeyword.TableCell:
                return new LayoutTableCell(_tree, element, style, pseudoElement);
            case CssValueKeyword.Block:
            case CssValueKeyword.Inline:
            case CssValueKeyword.RubyText:
                return CreateBox(element, style, pseudoElement);
            default:
                throw new InvalidOperationException($"The display type '{display}' is not defined.");
        }
    }

    private LayoutNode CreateBox(Element element, ComputedStyle style, CssPseudoElement? pseudoElement)
    {
        var display = style.Box.Display;
        switch (display.Inside)
        {
            case CssValueKeyword.Table:
                return new LayoutTable(_tree, element, style, pseudoElement);
            case CssValueKeyword.Flex:
            case CssValueKeyword.WebkitBox:
                return new LayoutBlock(_tree, element, style, LayoutBoxKind.Flex, pseudoElement);
            case CssValueKeyword.Grid:
                return new LayoutBlock(_tree, element, style, LayoutBoxKind.Grid, pseudoElement);
            case CssValueKeyword.FlowRoot:
                return new LayoutBlock(_tree, element, style, LayoutBoxKind.Block, pseudoElement);
            case CssValueKeyword.Flow:
            case CssValueKeyword.Ruby:
            case CssValueKeyword.Math:
                return display.IsBlock
                    ? new LayoutBlock(_tree, element, style, LayoutBoxKind.Block, pseudoElement)
                    : new LayoutInline(_tree, element, style, pseudoElement);
            default:
                throw new InvalidOperationException($"The display type '{display}' is not defined.");
        }
    }

    private static int FindSpan(Element element)
    {
        return element is TableColumnElement column
            ? column.Span
            : 1;
    }
}
