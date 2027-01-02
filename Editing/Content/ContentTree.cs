using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Rules;

namespace HyperText.Editing.Content;

// Finds the meaning of the nodes of a message for editing. This depends on computed styles and not
// on the kinds of the elements, because a message can use any element for any purpose.
internal sealed class ContentTree
{
    private readonly StyleEngine _styles;

    // Texts and pictures that a person cannot see, although they have a normal style, for example
    // because they are cut off. This needs the layout, so the caller has to find them.
    private readonly HashSet<Node> _hiddenNodes;
    private readonly Predicate<Element>? _isObject;
    private int _depth;
    private long _depthChangeCount;

    // The element that contains the whole message
    public Element Root { get; }

    public Document Document => Root.Document;

    // The level of the deepest element in the message. Several buttons need it after each change.
    public int Depth
    {
        get
        {
            if (_depth == 0 || _depthChangeCount != Document.ChangeCount)
            {
                _depth = NestingLevels.FindDeepest(Root);
                _depthChangeCount = Document.ChangeCount;
            }

            return _depth;
        }
    }

    // The counter styles and the like from the style sheets
    public StyleDefinitions Definitions => _styles.Definitions;

    public StyleEnvironment Environment => _styles.Environment;

    // The function finds elements that count as a single character or as a single block, apart from
    // those of HTML.
    public ContentTree(StyleEngine styles, Element root, Predicate<Element>? isObject = null)
        : this(styles, root, isObject, [])
    {
    }

    private ContentTree(StyleEngine styles, Element root, Predicate<Element>? isObject, HashSet<Node> hiddenNodes)
    {
        _styles = styles;
        Root = root;
        _isObject = isObject;
        _hiddenNodes = hiddenNodes;
    }

    // The same tree, in which some nodes count as hidden
    public ContentTree HideNodes(HashSet<Node> hiddenNodes)
    {
        return new ContentTree(_styles, Root, _isObject, hiddenNodes);
    }

    public ComputedStyle GetStyle(Element element)
    {
        return _styles.GetStyle(element).Style;
    }

    // The style of a text, which is that of the element around it
    public ComputedStyle GetStyle(Text text)
    {
        return GetStyle(text.ParentElement ?? Root);
    }

    // Whether a style sheet has rules for an element. Only quotes with their original CSS have
    // style sheets.
    public bool HasRules(Element element)
    {
        return _styles.HasDocumentRules(element);
    }

    // Whether a style sheet or an attribute sets a property for an element.
    public bool HasDeclaration(Element element, CssPropertyId property)
    {
        return _styles.HasDeclaration(element, property);
    }

    // Whether the message contains any rules.
    public bool HasStyleSheets()
    {
        return _styles.FindSheets().Exists(static sheet => !sheet.Sheet.Rules.IsEmpty);
    }

    public ContentKind Classify(Node node)
    {
        if (_hiddenNodes.Contains(node))
        {
            return ContentKind.Hidden;
        }

        if (node is Text text)
        {
            return IsBetweenParts(text)
                ? ContentKind.Hidden
                : ContentKind.Text;
        }

        if (node is not Element element)
        {
            return ContentKind.Hidden;
        }

        var display = GetStyle(element).Box.Display;
        if (display.IsNone)
        {
            return ContentKind.Hidden;
        }

        if (element is LineBreakElement)
        {
            return ContentKind.LineBreak;
        }

        // Media queries for small screens often display the cells of a table as blocks, and menus
        // often display list items inline. HTML still only allows them in a row or in a list.
        var isItem = element is ListItemElement { Parent: OrderedListElement or UnorderedListElement };
        if (isItem || element is TableElement or TableSectionElement or TableRowElement || IsCell(element))
        {
            return ContentKind.Block;
        }

        if (IsSymbol(element))
        {
            return display.IsInline || display.IsContents
                ? ContentKind.Symbol
                : ContentKind.BlockSymbol;
        }

        if (display.IsInlineFlow || display.IsContents)
        {
            return ContentKind.Inline;
        }

        // An empty box in a line only keeps other content apart. It must not end the paragraph.
        return display.IsInline && element.FirstChild is null
            ? ContentKind.Hidden
            : ContentKind.Block;
    }

    // The inline elements around a place, starting with the innermost one, up to the closest block
    public List<Element> GetInlines(Element container)
    {
        var elements = new List<Element>();
        for (var element = container; element is not null && element != Root; element = element.ParentElement)
        {
            if (Classify(element) is not ContentKind.Inline)
            {
                break;
            }

            elements.Add(element);
        }

        return elements;
    }

    // The closest block around a node, or the node itself.
    public Element FindBlock(Node node)
    {
        for (var current = node; current is not null && current != Root; current = current.Parent)
        {
            if (current is Element element && Classify(element) is ContentKind.Block)
            {
                return element;
            }
        }

        return Root;
    }

    // The closest element around a node whose content never moves out of it when the user deletes
    // something, for example the cell of a table.
    public Element FindFrame(Node node)
    {
        for (var current = node; current is not null && current != Root; current = current.Parent)
        {
            if (current is Element element && IsFrame(element))
            {
                return element;
            }
        }

        return Root;
    }

    public bool IsFrame(Element element)
    {
        if (element == Root || IsCell(element))
        {
            return true;
        }

        var display = GetStyle(element).Box.Display;
        if (display.IsTablePart || (display.IsInline && !display.IsInlineFlow))
        {
            return !IsSymbol(element);
        }

        // Each item of a flexbox is a column or a row of its own.
        return element.ParentElement is { } parent && parent != Root && HasColumns(parent);
    }

    // Whether the style of an element puts its children beside each other.
    public bool HasColumns(Element element)
    {
        return GetStyle(element).Box.Display.Inside is CssValueKeyword.Flex or CssValueKeyword.Grid or CssValueKeyword.WebkitBox;
    }

    // Whether an element is a part of a table that contains text.
    private static bool IsCell(Element element)
    {
        return element is TableCellElement or TableCaptionElement;
    }

    // Whether an empty element still is a place for the caret, because it has a height of its own.
    public bool HasHeightWithoutContent(Element element)
    {
        var display = GetStyle(element).Box.Display;
        return element == Root || display.IsListItem || display.Outside is CssValueKeyword.TableCell;
    }

    // Whether spaces beside each other and at the ends of a line disappear.
    public bool CollapsesSpaces(Text text)
    {
        return GetStyle(text).Text.WhiteSpaceCollapse is CssValueKeyword.Collapse or CssValueKeyword.PreserveBreaks;
    }

    // Whether a text only separates the items of a list or the cells of a table in the markup.
    private static bool IsBetweenParts(Text text)
    {
        return text.Parent is OrderedListElement or UnorderedListElement or TableElement or TableSectionElement or TableRowElement
            && string.IsNullOrWhiteSpace(text.Data);
    }

    // The user cannot place the caret into these elements.
    private bool IsSymbol(Element element)
    {
        if (_isObject?.Invoke(element) is true)
        {
            return true;
        }

        switch (element)
        {
            case ImageElement:
            case HorizontalRuleElement:
            case SvgRootElement:
            case InputElement:
            case ButtonElement:
            case SelectElement:
            case TextAreaElement:
            case MeterElement:
            case ProgressElement:
            case CanvasElement:
            case MediaElement:
            case InlineFrameElement:
            case EmbedElement:
            case ObjectElement:
            case MathMlElement { Name.LocalName: "math" }:
                return true;
            default:
                return false;
        }
    }
}
