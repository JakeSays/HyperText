using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Content;
using Std.Html.Editing.Formats;
using Std.Html.Editing.Paragraphs;
using Std.Html.Style;
using Std.Html.Style.Rules;
using Std.Html.Style.Scoping;

namespace Std.Html.Editing.Cleaning;

// Copies a message for a quote with its original CSS, which includes the media queries and the hidden elements. The "style" elements are at
// the start of the copy, and their rules only apply inside of it.
internal sealed class OriginalCopier
{
    private const int CancellationInterval = 256;

    // The new element for "html" is a box of its own, as the window was before. Nothing in it can cover the new text.
    private const string Isolation = "display: flow-root; position: relative; z-index: 0";

    // They only have a meaning for the body of a document.
    private static readonly string[] OldAttributes =
    [
        "alink",
        "background",
        "bgcolor",
        "bottommargin",
        "leftmargin",
        "link",
        "marginheight",
        "marginwidth",
        "rightmargin",
        "text",
        "topmargin",
        "vlink",
    ];

    private readonly StyleEngine _styles;
    private readonly StyleInliner _inliner;
    private readonly Document _document;
    private readonly bool _isDraft;
    private readonly DocumentFragment _result;
    private readonly Stack<CopyStep> _steps = [];
    private readonly List<Element> _preformattedElements = [];

    // Whether the body has an attribute with the color of links
    private readonly bool _hasLinkColor;

    // Writes the "style" attributes, and the style sheets that already belong to a part of a draft
    private readonly StyleScoper _writer;

    private OriginalCopier(StyleEngine styles, bool isDraft)
    {
        _styles = styles;
        _inliner = new StyleInliner(styles);
        _document = styles.Document;
        _isDraft = isDraft;
        _result = _document.CreateFragment();
        _hasLinkColor = ((Node?)_document.Body as Element)?.HasAttribute(HtmlAttribute.Link) is true;
        _writer = new StyleScoper(styles, null);
    }

    // The copy is not in the tree of the document. A draft becomes the whole new message, and not a part of it.
    public static DocumentFragment CreateCopy(StyleEngine styles, bool isDraft, CancellationToken cancellationToken)
    {
        var copier = new OriginalCopier(styles, isDraft);
        copier.Copy(cancellationToken);
        return copier._result;
    }

    private void Copy(CancellationToken cancellationToken)
    {
        if (_document.DocumentElement is not { } root || (Node?)_document.Body is not BodyElement body)
        {
            return;
        }

        PushContent(body, AddSheets(root, body));
        var count = 0;
        while (_steps.TryPop(out var step))
        {
            count++;
            if (count % CancellationInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            switch (step.Node)
            {
                case Text text:
                    step.Target.AppendChild(_document.CreateText(text.Data));
                    break;
                case Element element:
                    CopyElement(element, step.Target);
                    break;
                default:
                    // Comments and processing instructions
                    break;
            }
        }

        foreach (var element in _preformattedElements)
        {
            // The parser would ignore a line break directly after the start.
            if (element.FirstChild is Text text && text.Data.StartsWith('\n'))
            {
                BlockEditor.ReplaceLineBreak(text, 0);
            }
        }
    }

    // Adds the style sheets and the outermost elements. The result is the element for the content of the body.
    private ContainerNode AddSheets(Element root, BodyElement body)
    {
        var foreignSheets = new List<DocumentSheet>();
        foreach (var sheet in _styles.FindSheets())
        {
            if (_isDraft && sheet.Owner.ClassList.Contains(MessageParts.SheetClass))
            {
                AddSheet(sheet.Owner, _writer.Write(sheet.Sheet));
            }
            else
            {
                foreignSheets.Add(sheet);
            }
        }

        // A draft of this editor does not have anything else that could affect other parts.
        if (_isDraft && foreignSheets.Count == 0 && !root.HasAttributes && !body.HasAttributes)
        {
            return _result;
        }

        var scopeClass = FindFreeClass(root);
        var scoper = new StyleScoper(_styles, scopeClass);
        AddSheet(null, scoper.WriteBodyAttributes(body));
        foreach (var sheet in foreignSheets)
        {
            AddSheet(sheet.Owner, scoper.Write(sheet.Sheet));
        }

        var rootCopy = CopyRoot(root);
        var otherClasses = rootCopy.GetAttribute(HtmlAttribute.Class);
        rootCopy.SetAttribute(HtmlAttribute.Class, $"{scopeClass} {otherClasses}".TrimEnd());
        rootCopy.SetAttribute(HtmlAttribute.Style, StyleText.Join(rootCopy.GetAttribute(HtmlAttribute.Style), [Isolation]));
        return _result.AppendChild(rootCopy).AppendChild(CopyRoot(body));
    }

    // The owner is the element with the style sheet in the original.
    private void AddSheet(Element? owner, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var sheet = _document.CreateElement(HtmlTag.Style);
        sheet.SetAttribute(HtmlAttribute.Class, MessageParts.SheetClass);
        if (owner?.GetAttribute(HtmlAttribute.Media) is { Length: > 0 } media)
        {
            sheet.SetAttribute(HtmlAttribute.Media, media);
        }

        sheet.AppendChild(_document.CreateText(text));
        _result.AppendChild(sheet);
    }

    // The original can contain a quote that already has such a class.
    private static string FindFreeClass(Element root)
    {
        var classes = MessageParts.FindScopeClasses(root);
        var number = 1;
        while (classes.Contains(CreateClass(number)))
        {
            number++;
        }

        return CreateClass(number);
    }

    private static string CreateClass(int number)
    {
        return MessageParts.ScopeClassPrefix + number.ToString(CultureInfo.InvariantCulture);
    }

    // A rule at the start of the style sheets has the effect of the old attributes.
    private Element CopyRoot(Element element)
    {
        var copy = _document.CreateElement(HtmlTag.Div);
        CopyAttributes(element, copy);
        foreach (var name in OldAttributes)
        {
            copy.RemoveAttribute(name);
        }

        return copy;
    }

    private void PushContent(Element element, ContainerNode target)
    {
        for (var child = element.LastChild; child is not null; child = child.PreviousSibling)
        {
            _steps.Push(new CopyStep(child, target));
        }
    }

    private void CopyElement(Element element, ContainerNode target)
    {
        if (ContentCleaner.IsRemoved(element))
        {
            return;
        }

        if (element is ImageElement image && _styles.GetStyle(element).Style is var style && ContentCleaner.IsTracker(style))
        {
            // Such an image can keep other content apart by a pixel.
            if (!style.Box.Display.IsNone && style.Box.Position is not (CssValueKeyword.Absolute or CssValueKeyword.Fixed))
            {
                target.AppendChild(ContentCleaner.CreateSpacer(image, style, _inliner));
            }

            return;
        }

        if (element.Tag is HtmlTag.Noscript or HtmlTag.Object or HtmlTag.Slot)
        {
            // Only the content matters. The user sees the content of an object instead of its file.
            PushContent(element, target);
            return;
        }

        var isPlace = element is AnchorElement link && !AttributeCleaner.HasAddress(link);
        var copy = isPlace
            ? _document.CreateElement(HtmlTag.Span)
            : _document.CreateElement(element.Name);
        CopyAttributes(element, copy);
        if (isPlace && _inliner.FindStyleText(element) is { } placeStyle)
        {
            // The rules for anchors do not apply to the other element.
            copy.SetAttribute(HtmlAttribute.Style, placeStyle);
        }
        else if (_hasLinkColor && element is AnchorElement && !HasOwnColor(element))
        {
            var value = _styles.GetStyle(element).Style.GetResolvedValue(CssPropertyId.Color);
            var color = StyleInliner.Write([new CssDeclaration(CssPropertyId.Color, value, false)])!;
            copy.SetAttribute(HtmlAttribute.Style, StyleText.Join(copy.GetAttribute(HtmlAttribute.Style), [color]));
        }

        if (copy is PreformattedElement)
        {
            _preformattedElements.Add(copy);
        }

        target.AppendChild(copy);
        PushContent(element, copy);
    }

    private void CopyAttributes(Element element, Element copy)
    {
        AttributeCleaner.Copy(element, copy, _isDraft);
        AttributeCleaner.CopySources(element, copy);
        if (element.GetAttribute(HtmlAttribute.Style) is { } text && _writer.WriteAttribute(text) is { Length: > 0 } usedText)
        {
            copy.SetAttribute(HtmlAttribute.Style, usedText);
        }
    }

    private bool HasOwnColor(Element element)
    {
        return _styles.FindDeclarations(element).Exists(static item => item is { Property: CssPropertyId.Color, IsImplicit: false });
    }

    // One node that the result still lacks
    private readonly struct CopyStep
    {
        public Node Node { get; }

        public ContainerNode Target { get; }

        public CopyStep(Node node, ContainerNode target)
        {
            Node = node;
            Target = target;
        }
    }
}
