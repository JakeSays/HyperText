using System;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.Svg;
using HyperText.Layout.Forms;
using HyperText.Layout.Lists;
using HyperText.Layout.Pagination;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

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

    // The counters for the margins of pages, or null for the document
    private readonly PageCounters? _pageCounters;

    // The number of shadow trees around the current place. Their elements do not notice when the
    // content of a slot changes.
    private int _shadowDepth;

    // The number of elements before the current place that are ruby annotations or have emphasis
    // marks
    private int _annotationCount;

    // The last images for the mouse pointer. All elements inside of the one that defines them
    // inherit the same object.
    private CssListValue? _cursors;

    public bool HasReusedBoxes { get; private set; }

    // Whether a text contains the number of a counter, which depends on everything before it.
    public bool HasCounterTexts { get; private set; }

    // Whether ruby annotations or emphasis marks are in the document.
    public bool HasAnnotations => _annotationCount > 0;

    public LayoutTreeBuilder(LayoutTree tree, bool keepsBoxes = false, bool reusesBoxes = false, PageCounters? pageCounters = null)
    {
        _tree = tree;
        _keepsBoxes = keepsBoxes;
        _reusesBoxes = reusesBoxes;
        _pageCounters = pageCounters;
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

    // Creates the boxes for HTML inside an SVG image. The result is null if the element is not
    // displayed as a box.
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
            return previous is LayoutText layoutText && (style.PreservesBreaks || !EndsWithSpace(layoutText));
        }

        if (style.PreservesBreaks)
        {
            return true;
        }

        return previous switch
        {
            // If the source is missing, the container is the inline element in a ruby element that
            // is a block.
            null => context.Container is LayoutInline { Source: not null },
            LayoutListMarker => false,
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

        if (element is EmbedElement && !element.HasAttribute(HtmlAttribute.Src) && !element.HasAttribute(HtmlAttribute.Type))
        {
            return;
        }

        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        _tree.CheckCancellation();
        var style = elementStyle.Style;
        var quoteDepth = _quoteDepth;
        _tree.HasScrollParts |= style.Scroll.ScrollTargetGroup is CssValueKeyword.Auto;
        if (style.User.Cursor is CssListValue cursors && cursors != _cursors)
        {
            _cursors = cursors;
            _tree.Images.RequestCursors(cursors, style);
        }

        if (style.Box.Display.IsContents)
        {
            AddContent(element, elementStyle, context);
            AddButtonsWithoutBox(element, elementStyle, context);
            LeaveQuotes(style, quoteDepth);
            return;
        }

        if (element is HtmlElement { Tag: HtmlTag.Html } && element == _tree.Document.DocumentElement)
        {
            // The direction of the page is that of the body, and the root element cannot have
            // another one.
            style = _tree.Styles.CreateWithDirection(style, _tree.Root.Style.Direction);
        }

        var isInFirstLine = context.Container is LayoutBlock outerBlock && FirstLineStyles.HasStyledStart(outerBlock);
        if (FindUnchangedNode(element, elementStyle, isInFirstLine, out var itemNumber) is { } unchangedNode)
        {
            HasReusedBoxes = true;
            unchangedNode.Parent = context.Container;
            (unchangedNode as LayoutBox)?.ForgetContainer();
            AttachWithParts(unchangedNode, context);
            return;
        }

        var quotationMarkCount = _quotationMarkCount;
        var annotationCount = _annotationCount;
        var node = FindEmptiedInline(element, elementStyle) ?? CreateNode(element, style);
        node.Parent = context.Container;
        _tree.HasAnchors |= node.IsAnchor;
        _tree.HasInitialTargets |= node.Style.Scroll.ScrollInitialTarget is CssValueKeyword.Nearest;
        CountAnnotation(node);
        var isImage = element is ImageElement or InputElement { FieldKind: FieldKind.Image };
        var skipsContent = style.SkipsContent && node is LayoutBox { IsIsolated: true };
        var isCompleteField = !isImage && !skipsContent && node is LayoutBlock block && AddFieldContent(element, elementStyle, block);
        var hasContent = !isCompleteField
            && !isImage
            && !skipsContent
            && node is LayoutContainer and not LayoutReplaced and not LayoutTableColumn { IsGroup: false };
        var hasNumber = hasContent || (isImage && node is LayoutBlock);
        if (hasNumber && style.Box.Display.IsListItem && node is not LayoutFieldset)
        {
            itemNumber ??= _listNumbers.AddItem(element, style);
        }

        int? itemStep = itemNumber is null
            ? null
            : ListNumbers.GetItemStep(element);
        var origin = new CounterOrigin(element, null);
        _counters.Enter(origin, style, itemStep);
        AddScrollMarkGroup(element, elementStyle, node);
        if (!skipsContent)
        {
            AddScrollMark(element, elementStyle, node);
        }

        // The buttons and the marks of the page are inside of the root element.
        var isRoot = node is LayoutBox { IsDocumentElement: true };
        if (hasContent)
        {
            var container = FindContentContainer(node);
            var contentContext = new AttachContext(container);
            if (isRoot)
            {
                AttachPrecedingParts(node, contentContext);
            }

            if (itemNumber is { } number)
            {
                AddMarker(element, style, elementStyle.FindPseudoElement(CssPseudoElement.Marker), number, contentContext);
            }

            AddContent(element, elementStyle, contentContext);
            if (isRoot)
            {
                AddScrollButtons(element, elementStyle, node);
                AttachFollowingParts(node, contentContext);
            }

            if (node is LayoutBlock contentBlock)
            {
                if (container is LayoutInline { Children.Count: > 0 })
                {
                    contentBlock.Add(container);
                }

                AddFirstLetter(element, elementStyle, contentBlock);
            }
        }

        if (!isRoot)
        {
            AddScrollButtons(element, elementStyle, node);
        }

        AddColumnMarks(element, elementStyle, node);
        FillScrollMarkGroup(node);
        _counters.Leave(origin, style);
        LeaveQuotes(style, quoteDepth);
        if (_keepsBoxes && _shadowDepth == 0 && !_listNumbers.ContainsOuterItems(element))
        {
            elementStyle.LayoutData = new KeptNode(
                node,
                itemNumber,
                _quotationMarkCount != quotationMarkCount,
                quoteDepth,
                _quoteDepth,
                isInFirstLine,
                _annotationCount != annotationCount);
        }

        AttachWithParts(node, context);
    }

    // Adds a node together with the scroll buttons and the group of scroll marks beside it.
    private static void AttachWithParts(LayoutNode node, AttachContext context)
    {
        if (node.ScrollParts is null || node is LayoutBox { IsDocumentElement: true })
        {
            Attach(node, context);
            return;
        }

        AttachPrecedingParts(node, context);
        Attach(node, context);
        AttachFollowingParts(node, context);
    }

    // The box that receives the content of an element. A ruby element that is a block contains an
    // inline element with its text and annotations.
    private LayoutContainer FindContentContainer(LayoutNode node)
    {
        switch (node)
        {
            case LayoutFieldset fieldset:
                return fieldset.Content;
            case LayoutBlock { Style.Box.Display: { IsBlock: true, Inside: CssValueKeyword.Ruby } } block:
                return new LayoutInline(
                    _tree,
                    null,
                    _tree.CreateAnonymousStyle(
                        block.Style,
                        new StyleDisplay(
                            CssValueKeyword.Inline,
                            CssValueKeyword.Ruby)))
                {
                    Parent = block,
                };
            default:
                return (LayoutContainer)node;
        }
    }

    private void CountAnnotation(LayoutNode node)
    {
        if (node is LayoutInline { IsRubyAnnotation: true } || node.Style.HasEmphasisMarks)
        {
            _annotationCount++;
        }
    }

    // With "contain: style", the marks in an element do not count for the elements after it.
    private void LeaveQuotes(ComputedStyle style, int outerDepth)
    {
        if (CounterScopes.HasStyleContainment(style))
        {
            _quoteDepth = outerDepth;
        }
    }

    // What the last tree has for an element
    private KeptNode? FindKeptNode(ElementStyle style)
    {
        return _reusesBoxes && style.LayoutData is KeptNode kept && kept.Node.Tree == _tree
            ? kept
            : null;
    }

    // The box, text or inline element from the last tree, or null if something changed. An item
    // gets its number in any case.
    private LayoutNode? FindUnchangedNode(Element element, ElementStyle style, bool isInFirstLine, out int? itemNumber)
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

        // The file for an image can depend on the elements before it, and so does the role of a
        // "legend".
        var dependsOnSiblings = element is ImageElement { Parent: PictureElement } or HtmlElement { Tag: HtmlTag.Legend };
        var hasSameQuotes = !kept.HasQuotationMarks || kept.QuoteDepthBefore == _quoteDepth;
        if (dependsOnSiblings || isInFirstLine || kept.IsInFirstLine || !hasSameQuotes || itemNumber != kept.ItemNumber)
        {
            return null;
        }

        if (kept.HasQuotationMarks)
        {
            // An element around this one has to know about the marks, too.
            _quotationMarkCount++;
            _quoteDepth = kept.QuoteDepthAfter;
        }

        if (kept.HasAnnotations)
        {
            _annotationCount++;
        }

        return kept.Node;
    }

    // An inline element stays the same object even if its content changes, because the unchanged
    // lines still refer to it. The new content follows.
    private LayoutInline? FindEmptiedInline(Element element, ElementStyle style)
    {
        if (element is ObjectElement or VideoElement || FindKeptNode(style)?.Node is not LayoutInline inline)
        {
            // The first two can become a picture, although their style stays the same.
            return null;
        }

        inline.Children.Clear();
        inline.ScrollParts = null;
        inline.IsImplicitAnchor = false;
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
            AddDetails(details, style, context);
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

    // The summary is always the first part. The rest has a box of its own, whose style hides the
    // content if the element is closed.
    private void AddDetails(DetailsElement details, ElementStyle elementStyle, AttachContext context)
    {
        var style = elementStyle.Style;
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

        const CssPseudoElement Part = CssPseudoElement.DetailsContent;
        if (elementStyle.FindPseudoElement(Part) is not { Box.Display.IsNone: false } contentStyle)
        {
            return;
        }

        var node = contentStyle.Box.Display.IsContents
            ? null
            : CreateNode(details, contentStyle, Part);
        if (node is not null)
        {
            node.Parent = context.Container;
            MarkAnchor(node);
        }

        var origin = new CounterOrigin(details, Part);
        _counters.Enter(origin, contentStyle);
        var isHidden = contentStyle.SkipsContent && node is LayoutBox { IsIsolated: true };
        if (!isHidden && node is null or LayoutContainer)
        {
            var contentContext = node is LayoutContainer container
                ? new AttachContext(container)
                : context;
            AddGeneratedContent(details, elementStyle, CssPseudoElement.Before, contentContext, Part);
            foreach (var child in details.ComposedChildren)
            {
                if (child != summary)
                {
                    AddChild(child, contentStyle, contentContext);
                }
            }

            AddGeneratedContent(details, elementStyle, CssPseudoElement.After, contentContext, Part);
            if (node is LayoutBlock block)
            {
                AddFirstLetter(details, elementStyle, block);
            }
        }

        _counters.Leave(origin, contentStyle);
        if (node is not null)
        {
            context.Add(node);
        }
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

        // The element around the text does not have a box, because of "display: contents". An
        // anonymous one has its style.
        var wrapperStyle = AdaptToLine(_tree.CreateAnonymousStyle(style, StyleDisplay.Inline), context.Container);
        var wrapper = new LayoutInline(_tree, null, wrapperStyle);
        var node = new LayoutText(_tree, text, wrapper.Style, text.Data);
        new AttachContext(wrapper).Add(node);
        context.Add(wrapper, node);
    }

    // The text of an element with "display: contents" is in a line of the box around the element,
    // so the writing mode is that of the box. Chrome uses the one of the element, and draws the
    // characters across the other lines.
    private ComputedStyle AdaptToLine(ComputedStyle style, LayoutContainer container)
    {
        return _tree.Styles.CreateWithDirection(style, new CssWritingDirection(container.Style.Text.WritingMode, style.Direction.IsRightToLeft));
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
            case ImageElement or InputElement { FieldKind: FieldKind.Image } when FindContentImage(style, false) is { } contentImage:
                return new LayoutReplaced(_tree, element, style, contentImage);
            case ImageElement:
            case InputElement { FieldKind: FieldKind.Image }:
                return CreateImage(element, style);
            case SvgRootElement svg:
                var part = svg == _tree.Document.DocumentElement
                    ? _tree.ImagePart
                    : null;
                return new LayoutReplaced(_tree, element, style, SvgContent.Create(_tree.Engine, svg, style, part));
            case CanvasElement canvas:
                // Nothing can draw into it, but it needs its place.
                return new LayoutReplaced(_tree, element, style, new ReplacedContent(canvas.Width, canvas.Height));
            case InlineFrameElement:
                return new LayoutReplaced(_tree, element, style, _tree.Images.FindContent(element));
            case ObjectElement or EmbedElement or VideoElement when CreateFile(element, style) is { } file:
                return file;
            case FieldSetElement:
                return new LayoutFieldset(_tree, element, style);
            case HtmlElement { Tag: HtmlTag.Br }:
                return new LayoutText(_tree, element, style, LineBreak, LayoutTextKind.LineBreak);
            case HtmlElement { Tag: HtmlTag.Wbr }:
                return new LayoutText(_tree, element, style, BreakOpportunity, LayoutTextKind.BreakOpportunity);
            default:
                return FindContentImage(style, true) is { } image
                    ? new LayoutReplaced(_tree, element, style, image)
                    : CreateField(element, style) ?? CreateNode(element, style, null);
        }
    }

    // The box for the file of an "object" or "embed", or for the poster of a video. The result is
    // null if the element displays the content inside of its tag instead. We cannot show other
    // pages or programs, so their place is empty.
    private LayoutReplaced? CreateFile(Element element, ComputedStyle style)
    {
        if (_tree.Images.HasPicture(element))
        {
            var content = _tree.Images.FindContent(element) ?? ReplacedContent.Missing;
            var isAvailable = content != ReplacedContent.Unavailable && !content.IsPostponed;
            return isAvailable || element is EmbedElement
                ? new LayoutReplaced(_tree, element, style, content)
                : null;
        }

        return element is EmbedElement or ObjectElement { HasFallbackContent: false }
            ? new LayoutReplaced(_tree, element, style, null)
            : null;
    }

    private LayoutContainer CreateImage(Element image, ComputedStyle style)
    {
        if (image.HasAttribute(HtmlAttribute.Srcset) || image.Parent is PictureElement)
        {
            _tree.AddAdaptiveImage(image);
        }

        var content = _tree.Images.FindContent(image);
        if (content is { IsPostponed: true })
        {
            return ImagePlaceholder.Create(_tree, image, style, _tree.Images.NeedsLayoutWidth(image));
        }

        var hasSource = !string.IsNullOrEmpty(image.GetAttribute(HtmlAttribute.Src)) || image.HasAttribute(HtmlAttribute.Srcset);
        var isUnavailable = content == ReplacedContent.Unavailable
            || (content is null && !hasSource && !string.IsNullOrEmpty(MissingImage.FindText(image, _tree.Texts)));
        return isUnavailable
            ? MissingImage.Create(_tree, image, style, _tree.Images.MissingIcon)
            : new LayoutReplaced(_tree, image, style, content ?? ReplacedContent.Missing, needsLayoutWidth: _tree.Images.NeedsLayoutWidth(image));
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
            case CssValueKeyword.Math:
                return new LayoutFormula(_tree, element, style);
            case CssValueKeyword.Flow:
            case CssValueKeyword.Ruby:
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
