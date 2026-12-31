using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Layout.Boxes;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using HyperText.Style;
using HyperText.Style.Images;

namespace HyperText.Editing.Cleaning;

// Copies the content of a message for another one. The copy looks the same, but does not need the
// style sheets, and only contains what the user can see. Otherwise, people would pass on hidden
// text and tracking images that they do not know about.
internal sealed partial class ContentCleaner
{
    private const int CancellationInterval = 256;

    private readonly StyleEngine _styles;
    private readonly PageText _text;
    private readonly HashSet<LayoutNode> _visibleNodes;

    // The sizes of the lines of hidden texts that keep other content apart
    private readonly Dictionary<LayoutNode, List<Vector2>> _hiddenLines;

    private readonly ImageSourceSelector _imageSources;
    private readonly GeneratedContents _generatedContents;
    private readonly StyleInliner _inliner;
    private readonly Document _document;
    private readonly bool _isDraft;

    // The rest of the work. The next step is on top.
    private readonly Stack<CopyStep> _steps = [];
    private readonly List<Element> _preformattedElements = [];

    // Whether the body has an attribute with the color of links.
    private readonly bool _hasLinkColor;

    // Whether the copy contains boxes that relate to the window, and boxes that can be longer than
    // the content around them.
    private bool _hasAbsoluteBoxes;
    private bool _hasFloatingBoxes;

    // The page is the finished layout of the document. A draft becomes the whole new message, and
    // not a part of it.
    public ContentCleaner(StyleEngine styles, RenderedPage page, ImageSourceSelector imageSources, bool isDraft = false)
    {
        _isDraft = isDraft;
        var visibleContent = VisibleContentFinder.Find(page);
        _styles = styles;
        _text = page.Text;
        _visibleNodes = visibleContent.Nodes;
        _hiddenLines = visibleContent.HiddenLines;
        _imageSources = imageSources;
        _document = styles.Document;
        _generatedContents = new GeneratedContents(page.Tree);
        _inliner = new StyleInliner(styles);
        _hasLinkColor = ((Node?)_document.Body as Element)?.HasAttribute(HtmlAttribute.Link) is true;
    }

    // The copy is not in the tree of the document.
    public DocumentFragment CreateCopy(CancellationToken cancellationToken = default)
    {
        var result = _document.CreateFragment();
        if (_document.DocumentElement is not { } root || (Node?)_document.Body is not BodyElement body)
        {
            return result;
        }

        var rootCopy = CopyRoot(root);
        var bodyCopy = CopyRoot(body);
        PushContent(body, bodyCopy, false);
        var count = 0;
        while (_steps.TryPop(out var step))
        {
            count++;
            if (count % CancellationInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            Run(step);
        }

        foreach (var element in _preformattedElements)
        {
            // The parser would ignore a line break directly after the start.
            if (element.FirstChild is Text text && text.Data.StartsWith('\n'))
            {
                BlockEditor.ReplaceLineBreak(text, 0);
            }
        }

        if (!_isDraft)
        {
            KeepInside(bodyCopy);
        }

        AppendRoot(bodyCopy, rootCopy);
        AppendRoot(rootCopy, result);
        return result;
    }

    // Adds the element to the target. If the element does not do anything, its content is enough.
    private static void AppendRoot(Element element, ContainerNode target)
    {
        if (element.HasAttributes)
        {
            target.AppendChild(element);
            return;
        }

        while (element.FirstChild is { } child)
        {
            target.AppendChild(child);
        }
    }

    // Boxes that leave the normal order of the content must not cover the text of the new message.
    private void KeepInside(Element bodyCopy)
    {
        if (_hasAbsoluteBoxes)
        {
            StyleText.Set(bodyCopy, "position", "relative");
            StyleText.Set(bodyCopy, "z-index", "0");
        }

        if (_hasFloatingBoxes)
        {
            StyleText.Set(bodyCopy, "display", "flow-root");
        }
    }

    private void Run(CopyStep step)
    {
        switch (step.Node)
        {
            case var node when step.IsFinished:
                step.Target.AppendChild(node);
                break;
            case Text text:
                if (step.IsShown || IsVisible(text))
                {
                    step.Target.AppendChild(_document.CreateText(text.Data));
                }
                else if (_text.FindBox(text) is { } box && _hiddenLines.TryGetValue(box, out var sizes))
                {
                    AddSpacers(sizes, step.Target);
                }

                break;
            case Element element:
                CopyElement(element, step);
                break;
            default:
                // Comments and processing instructions
                break;
        }
    }

    private void CopyElement(Element element, CopyStep step)
    {
        // If a box displays something else than a picture, it does not have any content.
        var isPicture = element is ObjectElement or EmbedElement && _text.FindBox(element) is LayoutReplaced { Content: not null };
        if (!isPicture && IsRemoved(element))
        {
            return;
        }

        if (!isPicture && element.Tag is HtmlTag.Noscript or HtmlTag.Object or HtmlTag.Slot)
        {
            // Only the content matters. If the file of an object is not a picture, the user sees
            // its content instead.
            PushContent(element, step.Target, step.IsShown);
            return;
        }

        var style = _styles.GetStyle(element).Style;
        if (!step.IsShown && !IsOnPage(element, style))
        {
            return;
        }

        if (isPicture || element is ImageElement)
        {
            CopyImage(element, style, step.Target);
            return;
        }

        _hasAbsoluteBoxes |= style.Box.Position is CssValueKeyword.Absolute or CssValueKeyword.Fixed;
        _hasFloatingBoxes |= style.Box.Float is not CssValueKeyword.None;
        var copy = CreateCopy(element, FindName(element));
        CopyStyle(element, style, copy);
        if (copy is PreformattedElement)
        {
            _preformattedElements.Add(copy);
        }

        step.Target.AppendChild(copy);
        PushContent(element, copy, step.IsShown || IsWhole(element));
    }

    private Element CreateCopy(Element element, ElementName name)
    {
        var copy = _document.CreateElement(name);
        AttributeCleaner.Copy(element, copy, _isDraft);
        return copy;
    }

    private static void SetStyle(Element copy, List<CssDeclaration> declarations)
    {
        if (StyleInliner.Write(declarations) is { } text)
        {
            copy.SetAttribute(HtmlAttribute.Style, text);
        }
    }

    // Whether an element is one of the old kinds of "pre". The content of some of them can only be
    // text, so the editor could not add a line break to it.
    public static bool IsOldPreformatted(Element element)
    {
        return element.Tag is HtmlTag.Listing or HtmlTag.Plaintext or HtmlTag.Xmp;
    }

    private ElementName FindName(Element element)
    {
        if (IsOldPreformatted(element))
        {
            return ElementName.Create(MarkupNamespace.Html, "pre");
        }

        // The default style sheet adds quotation marks to the element "q", so a message with other
        // marks needs another element.
        var hasOtherMarks = element.Tag is HtmlTag.Q
            && (HasOwnPart(element, CssPseudoElement.Before) || HasOwnPart(element, CssPseudoElement.After));
        return hasOtherMarks || (element is AnchorElement link && !AttributeCleaner.HasUri(link))
            ? ElementName.Create(MarkupNamespace.Html, "span")
            : element.Name;
    }

    private void PushContent(Element element, ContainerNode target, bool isShown)
    {
        if (CreatePart(element, CssPseudoElement.After) is { } partAfter)
        {
            _steps.Push(new CopyStep(partAfter, target, isShown, true));
        }

        var children = new List<Node>();
        foreach (var child in element.ComposedChildren)
        {
            // The element "picture" only chooses the URI of its image.
            if (element is not PictureElement || child is ImageElement)
            {
                children.Add(child);
            }
        }

        for (var i = children.Count; i >= 1; i--)
        {
            _steps.Push(new CopyStep(children[i - 1], target, isShown, false));
        }

        if (CreatePart(element, CssPseudoElement.Before) is { } partBefore)
        {
            _steps.Push(new CopyStep(partBefore, target, isShown, true));
        }
    }

    private void CopyStyle(Element element, ComputedStyle style, Element copy)
    {
        var text = _inliner.FindStyleText(element);
        if (text != element.GetAttribute(HtmlAttribute.Style) && StyleText.FindUnknown(element) is { Count: > 0 } unknownDeclarations)
        {
            text = StyleText.Join(text, unknownDeclarations);
        }

        if (_hasLinkColor && element is AnchorElement && !HasOwnColor(element))
        {
            var color = new CssDeclaration(CssPropertyId.Color, style.GetResolvedValue(CssPropertyId.Color), false);
            text = StyleText.Join(text, [StyleInliner.Write([color])!]);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            copy.SetAttribute(HtmlAttribute.Style, text);
        }

        if (style.Box.Position is CssValueKeyword.Fixed)
        {
            // The place would not depend on the original anymore, but on the window with the new
            // message.
            StyleText.Set(copy, "position", "absolute");
        }
    }

    private bool HasOwnColor(Element element)
    {
        return _styles.FindDeclarations(element).Exists(static item => item is { Property: CssPropertyId.Color, IsImplicit: false });
    }

    // One element, text or finished copy that the result still lacks
    private readonly struct CopyStep
    {
        public Node Node { get; }

        public ContainerNode Target { get; }

        // Whether the node is in something that the user sees as a whole, such as a drawing. Its
        // parts do not have boxes of their own.
        public bool IsShown { get; }

        // Whether the node is a copy already.
        public bool IsFinished { get; }

        public CopyStep(Node node, ContainerNode target, bool isShown, bool isFinished)
        {
            Node = node;
            Target = target;
            IsShown = isShown;
            IsFinished = isFinished;
        }
    }
}
