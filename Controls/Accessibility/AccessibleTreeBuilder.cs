using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Text;
using Avalonia.Automation.Peers;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Formulas;
using HyperText.Layout.Inline;
using HyperText.Layout.Links;
using HyperText.Layout.Lists;
using HyperText.Layout.Positions;
using HyperText.Layout.ScrollMarks;
using HyperText.Layout.Styles;
using HyperText.Painting.Pages;
using HyperText.Painting.ScrollMarks;
using HyperText.Style;

namespace HyperText.Controls.Accessibility;

// Creates the tree for screen readers. It only contains elements that matter to a listener, so most
// boxes are missing in it.
internal sealed class AccessibleTreeBuilder
{
    private const char LineBreak = '\n';

    // In CSS pixels. Smaller images only count the readers of a message or keep other content
    // apart.
    private const float MinimumImageSize = 3;

    private readonly RenderedPage _page;
    private readonly PageAreas _areas;
    private readonly ScrollMarkStore _marks;
    private readonly InactiveTabs _inactiveTabs;
    private readonly bool _isEditable;

    // The text of the whole page. Each element refers to a part of it.
    private readonly StringBuilder _text = new();
    private readonly Dictionary<Element, ContentRange> _contents = [];

    // The elements with a label, in the order of their ends
    private readonly List<LabeledRange> _labels = [];

    // The current text, until something else follows
    private readonly ImmutableArray<TextPiece>.Builder _pieces = ImmutableArray.CreateBuilder<TextPiece>();
    private int _pieceStart;

    // Whether the current text only consists of the number of a list item. The text of the item
    // continues it.
    private bool _isMarker;

    // The element that gets the next one as its child
    private AccessibleElement _parent;

    // The node in the document around the current box
    private Node _container;

    // The outermost element with "display: contents" around each node, but inside of the container
    private readonly Dictionary<Node, Element?> _outermostElements = [];
    private Node? _outermostContainer;

    // The table with data around the current box, or null
    private DataTable? _table;

    // Whether the current text is already the name of a field.
    private bool _isInRedundantLabel;

    private AccessibleTreeBuilder(RenderedPage page, ScrollMarkStore marks, AccessibleElement root, bool isEditable)
    {
        _page = page;
        _areas = PageAreas.Create(page);
        _marks = marks;
        _inactiveTabs = InactiveTabs.Find(marks);
        _parent = root;
        _container = page.Tree.Document;
        _isEditable = isEditable;
    }

    public static AccessibleTree Build(RenderedPage page, ScrollMarkStore marks, bool isEditable)
    {
        var root = new AccessibleElement(ElementRole.Document, page.Tree.Document, page.Tree.Root);
        var builder = new AccessibleTreeBuilder(page, marks, root, isEditable);
        builder.Visit(page.Tree.Root, null);
        builder.CompleteText();
        root.Content = builder.CreateContent(0);
        return new AccessibleTree(root, builder._areas, page.Tree.Texts, builder._text.ToString(), builder._contents, builder._labels);
    }

    // The block contains the text around the node.
    private void Visit(LayoutNode node, BlockText? block)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (node is LayoutBox && _inactiveTabs.Contains(node))
        {
            return;
        }

        if (node.PseudoElement is not null && ScrollMarkTargets.FindStart(node) is { } part)
        {
            VisitScrollPart(part, node, block);
        }
        else if (node is { PseudoElement: CssPseudoElement.InnerElement, Source: DetailsElement details })
        {
            // The usual title is not a part of the document, so the element stands for it.
            AddElement(ElementRole.Summary, details, new Content(node), block);
        }
        else if (node.PseudoElement is not null)
        {
            VisitGenerated(node, block);
        }
        else if (node is LayoutText text)
        {
            AddText(text, block);
        }
        else
        {
            var content = new Content(node);
            if (node.Source is Element element)
            {
                VisitElement(element, content, block);
            }
            else
            {
                VisitContent(content, block);
            }
        }
    }

    // Adds a scroll button, a scroll mark, or the group of the marks. The marks work like tabs or
    // like links.
    private void VisitScrollPart(StyleTarget part, LayoutNode node, BlockText? block)
    {
        var isGroup = part.PseudoElement is CssPseudoElement.ScrollMarkerGroup;
        var isMark = part.PseudoElement is CssPseudoElement.ScrollMarker;
        if ((!isGroup && !node.IsVisible) || (!isMark && IsHidden(part.Element)))
        {
            return;
        }

        var hasTabs = isGroup
            ? _marks.Lists.Find(list => list.Key == part) is { HasTabs: true }
            : _marks.FindList(part) is { HasTabs: true };
        ElementRole role;
        if (isGroup)
        {
            role = hasTabs
                ? ElementRole.TabList
                : ElementRole.Group;
        }
        else if (isMark)
        {
            role = hasTabs
                ? ElementRole.Tab
                : ElementRole.Link;
        }
        else
        {
            role = ElementRole.Button;
        }

        CompleteText();
        SeparateBox(node);
        var start = _text.Length;
        var item = new AccessibleElement(role, part, _page.Tree.Engine.FindPartState(part), node);
        var parent = _parent;
        _parent = item;
        if (FindAlternativeText(node.Style) is { } alternative)
        {
            AddWords(node, alternative);
        }
        else
        {
            VisitContent(new Content(node), block);
        }

        CompleteText();
        _parent = parent;
        item.Content = CreateContent(start);
        if (!isGroup)
        {
            // The name already contains the text.
            item.Children.Clear();
        }
        else if (!hasTabs)
        {
            item.Landmark = AutomationLandmarkType.Navigation;
        }

        if (!isGroup || item.Children.Count > 0)
        {
            _parent.Children.Add(item);
        }

        SeparateBox(node);
    }

    // Numbers and texts of the style belong to the text. Bullets and images do not, unless they
    // have an alternative text.
    private void VisitGenerated(LayoutNode node, BlockText? block)
    {
        if (node is LayoutText text)
        {
            if (!text.IsSymbolMarker)
            {
                AddText(text, block);
            }
        }
        else if (FindAlternativeText(node.Style) is { } alternative)
        {
            AddWords(node, alternative);
        }
        else if (node is not LayoutListMarker marker)
        {
            VisitContent(new Content(node), block);
        }
        else if (marker.MarkerKind is ListMarkerKind.Text or ListMarkerKind.Content)
        {
            CompleteText();
            VisitChildren(new Content(node), new BlockText(marker.InlineContent));
            _isMarker = _pieces.Count > 0;
        }
    }

    // The text after the slash in "content: url(...) / 'text'"
    private static string? FindAlternativeText(ComputedStyle style)
    {
        return style.Rare.Content is CssListValue { Separator: CssListSeparator.Slash, Values: [_, var alternative] }
            ? alternative switch
            {
                CssStringValue text => text.Text,
                CssListValue { Values: [CssStringValue text] } => text.Text,
                _ => null,
            }
            : null;
    }

    private void VisitElement(Element element, Content content, BlockText? block)
    {
        if (IsHidden(element) || _inactiveTabs.Contains(element))
        {
            return;
        }

        var container = _container;
        _container = element;
        var start = _text.Length;
        if (element is LineBreakElement)
        {
            CompleteText();
            Separate(LineBreak);
        }
        else if (FindRole(element, content.Box) is { } role && content.IsVisible)
        {
            AddElement(role, element, content, block);
        }
        else if (element is LabelElement label && IsRedundant(label))
        {
            CompleteText();
            _isInRedundantLabel = true;
            VisitContent(content, block);
            CompleteText();
            _isInRedundantLabel = false;
        }
        else if (content.Box is LayoutTable)
        {
            VisitLayoutTable(content, block);
        }
        else
        {
            VisitContent(content, block);
        }

        // Other elements can refer to this one. The content of a hidden element is not in the text.
        var canHaveReference = element is LabelElement or LegendElement or TableCaptionElement or HtmlElement { IsLabelable: true } || element.HasAttribute(HtmlAttribute.Id);
        if (canHaveReference && content.IsVisible)
        {
            _contents[element] = CreateContent(start);
        }

        if (content.IsVisible)
        {
            AddLabel(element, start);
        }

        _container = container;
    }

    private ContentRange CreateContent(int start)
    {
        return new ContentRange(new TextRange(start, _text.Length), _labels.Count);
    }

    // The label replaces the content of the element in the name of another one around it.
    private void AddLabel(Element element, int start)
    {
        if (FindOuterLabel(element, HasText(new TextRange(start, _text.Length))) is not { } label)
        {
            return;
        }

        if (_text.Length == start)
        {
            // Empty neighbors would otherwise be at the same place.
            _text.Append(AccessibleTree.SoftHyphen);
        }

        _labels.Add(new LabeledRange(new TextRange(start, _text.Length), label, _labels.Count));
    }

    // What an element contributes to the names around it in place of its content, or null if the
    // content is the best name
    private static string? FindOuterLabel(Element element, bool hasContent)
    {
        switch (element)
        {
            case SelectElement:
                // Only the selected lines of a list are its value.
                return FieldStates.FindValue(element);
            case TextFieldElement or MeterElement or ProgressElement when hasContent:
                // In the text around a field, its value is more important than its name.
                return null;
            case ImageElement when !hasContent && element.HasAttribute(HtmlAttribute.Alt):
                return null;
        }

        var label = AccessibleNames.FindLabel(element);
        return label is null && !hasContent
            ? AccessibleNames.FindTitle(element) ?? AccessibleNames.FindHint(element)
            : label;
    }

    // Whether a part that ends now contains a text or a label
    private bool HasText(TextRange range)
    {
        return !IsBlank(range) || (_labels.Count > 0 && _labels[^1].Characters.Start >= range.Start);
    }

    private static bool IsHidden(Element element)
    {
        return string.Equals(element.AriaHidden, "true", StringComparison.OrdinalIgnoreCase) || element.RenderingData is ElementStyle { Style.IsInert: true };
    }

    private ElementRole? FindRole(Element element, LayoutNode? box)
    {
        if (AriaRoles.FindName(element) is { } name)
        {
            return AriaRoles.FindRole(name);
        }

        switch (element)
        {
            case TableElement table:
                return box is not null && DataTableRules.IsDataTable(table, box, _page.Text, _areas, _isEditable)
                    ? ElementRole.Table
                    : null;
            case TableRowElement:
                return _table is null
                    ? null
                    : ElementRole.Row;
            case TableCellElement cell:
                if (_table is null)
                {
                    return null;
                }

                return cell.Tag is HtmlTag.Th
                    ? ElementRole.HeaderCell
                    : ElementRole.Cell;
            default:
                return NativeRoles.Find(element, box);
        }
    }

    private void AddElement(ElementRole role, Element element, Content content, BlockText? block)
    {
        CompleteText();
        SeparateBox(content.Box);
        var start = _text.Length;
        var item = new AccessibleElement(role, element, content.Box);
        var parent = _parent;
        var table = _table;
        _parent = item;
        Fill(role, item, element, content, block);
        CompleteText();
        _parent = parent;
        _table = table;
        item.Content = CreateContent(start);
        Complete(item, element);
        SeparateBox(content.Box);
    }

    // Adds everything to an element that its role allows.
    private void Fill(ElementRole role, AccessibleElement item, Element element, Content content, BlockText? block)
    {
        switch (role)
        {
            case ElementRole.Image:
                AddImageContent(element);
                break;
            case ElementRole.Text when element is MathMlElement:
                _text.Append(' ').Append(FormulaText.Create(element)).Append(' ');
                break;
            case ElementRole.Separator:
                break;
            case ElementRole.TextField:
            case ElementRole.ComboBox:
            case ElementRole.Slider:
            case ElementRole.SpinButton:
            case ElementRole.ProgressBar:
                // The value is a part of the text around the field.
                _text.Append(' ').Append(FieldStates.FindValue(element)).Append(' ');
                break;
            case ElementRole.Table:
                _table = new DataTable();
                VisitContent(content, block);
                break;
            case ElementRole.Row:
                _table?.StartRow();
                VisitContent(content, block);
                break;
            case ElementRole.Cell:
            case ElementRole.HeaderCell:
                _table?.AddCell(item);
                _table = null;
                VisitContent(content, block);
                break;
            case ElementRole.Heading:
                item.Level = NativeRoles.FindLevel(element);
                VisitContent(content, block);
                break;
            case ElementRole.Group:
                item.Landmark = AriaRoles.FindName(element) is { } name
                    ? AriaRoles.FindLandmark(name)
                    : NativeRoles.FindLandmark(element);
                VisitContent(content, block);
                break;
            case ElementRole.Text:
            case ElementRole.Link:
            case ElementRole.List:
            case ElementRole.ListItem:
            case ElementRole.Quote:
            case ElementRole.Button:
            case ElementRole.Summary:
            case ElementRole.CheckBox:
            case ElementRole.RadioButton:
            case ElementRole.ListBox:
            case ElementRole.Option:
                VisitContent(content, block);
                break;
            case ElementRole.Document:
            default:
                throw new InvalidOperationException($"The role {role} is not possible for an element.");
        }
    }

    // The alternative text is a part of the text around the image. A map contains the links of an
    // image.
    private void AddImageContent(Element element)
    {
        if (AccessibleNames.FindAlternativeText(element) is { Length: > 0 } text)
        {
            _text.Append(' ').Append(text).Append(' ');
        }

        if (element is ImageElement image && ImageMaps.FindMap(image) is { } map)
        {
            foreach (var node in map.Descendants)
            {
                if (node is AreaElement area && NativeRoles.IsLink(area))
                {
                    _parent.Children.Add(new AccessibleElement(ElementRole.Link, area, _parent.Box));
                }
            }
        }
        else if (element is SvgRootElement)
        {
            foreach (var node in element.Descendants)
            {
                if (node is SvgAnchorElement link && NativeRoles.IsLink(link))
                {
                    _parent.Children.Add(new AccessibleElement(ElementRole.Link, link, _parent.Box));
                }
            }
        }
    }

    // Adds a finished element to its parent, unless it is useless for a listener.
    private void Complete(AccessibleElement item, Element element)
    {
        switch (item.Role)
        {
            case ElementRole.Text:
                item.Hint = AccessibleNames.FindTitle(element);
                item.Children.Clear();
                break;
            case ElementRole.Heading:
            case ElementRole.Link:
            case ElementRole.Button:
            case ElementRole.Summary:
            case ElementRole.CheckBox:
            case ElementRole.RadioButton:
            case ElementRole.Option:
                if (item.Children.TrueForAll(static child => child is { Role: ElementRole.Text or ElementRole.Image, Children.Count: 0 }))
                {
                    item.Children.Clear();
                }

                break;
            case ElementRole.ListItem:
            case ElementRole.Cell:
            case ElementRole.HeaderCell:
                if (item.Children is [{ Role: ElementRole.Text, Hint: null }])
                {
                    item.Children.Clear();
                }

                break;
            case ElementRole.Group:
                if (item.Landmark is null && !HasName(element))
                {
                    _parent.Children.AddRange(item.Children);
                    return;
                }

                break;
            case ElementRole.Image:
            case ElementRole.List:
            case ElementRole.Table:
            case ElementRole.Row:
            case ElementRole.Quote:
            case ElementRole.Separator:
            case ElementRole.TextField:
            case ElementRole.ComboBox:
            case ElementRole.ListBox:
            case ElementRole.Slider:
            case ElementRole.SpinButton:
            case ElementRole.ProgressBar:
                break;
            case ElementRole.Document:
            default:
                throw new InvalidOperationException($"The role {item.Role} is not possible for an element.");
        }

        if (HasInformation(item, element))
        {
            _parent.Children.Add(item);
        }
    }

    private bool HasName(Element element)
    {
        if (AccessibleNames.HasLabel(element) || AccessibleNames.FindTitle(element) is not null)
        {
            return true;
        }

        return element switch
        {
            OptionGroupElement => element.HasAttribute(HtmlAttribute.Label),
            FieldSetElement => AccessibleNames.FindChild(element, HtmlTag.Legend) is { } legend && _contents.TryGetValue(legend, out var content) && !IsBlank(content.Characters),
            _ => false,
        };
    }

    private bool HasInformation(AccessibleElement item, Element element)
    {
        switch (item.Role)
        {
            case ElementRole.Image:
                return IsImportant(item, element);
            case ElementRole.Text:
            case ElementRole.Heading:
            case ElementRole.List:
            case ElementRole.ListItem:
            case ElementRole.Quote:
            case ElementRole.Group:
                return item.Children.Count > 0 || HasName(element) || HasText(item.Content.Characters);
            case ElementRole.Link:
                // An empty link can still be visible, for example because of its background.
                return item.Children.Count > 0
                    || HasName(element)
                    || HasText(item.Content.Characters)
                    || (item.Box is { } box && _areas.Find(box) is { IsEmpty: false });
            case ElementRole.Table:
            case ElementRole.Row:
            case ElementRole.Cell:
            case ElementRole.HeaderCell:
            case ElementRole.Separator:
            case ElementRole.Button:
            case ElementRole.Summary:
            case ElementRole.CheckBox:
            case ElementRole.RadioButton:
            case ElementRole.TextField:
            case ElementRole.ComboBox:
            case ElementRole.ListBox:
            case ElementRole.Option:
            case ElementRole.Slider:
            case ElementRole.SpinButton:
            case ElementRole.ProgressBar:
                return true;
            case ElementRole.Document:
            default:
                throw new InvalidOperationException($"The role {item.Role} is not possible for an element.");
        }
    }

    // An empty alternative text marks a decoration. If the text is missing, the listener should
    // know that there is an image.
    private bool IsImportant(AccessibleElement item, Element element)
    {
        if (item.Children.Count > 0 || AccessibleNames.HasLabel(element))
        {
            return true;
        }

        var text = AccessibleNames.FindAlternativeText(element) ?? AccessibleNames.FindTitle(element);
        if (text is not null)
        {
            return text.Length > 0;
        }

        var minimumSize = MinimumImageSize * _page.Tree.PageScale;
        return element is ImageElement or ObjectElement or EmbedElement or VideoElement
            && _areas.Find(item.Box!) is { } area
            && area.Width > minimumSize
            && area.Height > minimumSize;
    }

    // Whether the text of a label is already the name of its check box, and nothing else is in the
    // label.
    private static bool IsRedundant(LabelElement label)
    {
        return label.Control is InputElement { FieldKind: FieldKind.CheckBox or FieldKind.RadioButton } field
            && !AccessibleNames.HasLabel(field)
            && (label.FirstElementChild is null || (label.FirstElementChild == field && field.NextElementSibling is null));
    }

    // The rows of another table do not belong to the one around it.
    private void VisitLayoutTable(Content content, BlockText? block)
    {
        var table = _table;
        _table = null;
        VisitContent(content, block);
        _table = table;
    }

    private void VisitContent(Content content, BlockText? block)
    {
        if (content.Box is not LayoutBox box)
        {
            VisitChildren(content, block);
            return;
        }

        var innerText = box is LayoutBlock { HasLines: true } lines
            ? new BlockText(lines.InlineContent)
            : block;
        EndText();
        SeparateBox(box);
        VisitChildren(content, innerText);
        EndText();
        SeparateBox(box);
    }

    // Neighbors with the same element around them belong together, even if this element does not
    // have a box.
    private void VisitChildren(Content content, BlockText? block)
    {
        var index = 0;
        while (index < content.Nodes.Count)
        {
            var element = FindElementWithoutBox(content.Nodes[index]);
            if (element is null)
            {
                Visit(content.Nodes[index], block);
                index++;
                continue;
            }

            var end = index + 1;
            while (end < content.Nodes.Count && FindElementWithoutBox(content.Nodes[end]) == element)
            {
                end++;
            }

            VisitElement(element, new Content(element, content.Nodes[index..end]), block);
            index = end;
        }
    }

    // The outermost element with "display: contents" between the current element and a box, or null
    // if there is none
    private Element? FindElementWithoutBox(LayoutNode node)
    {
        if (node is { Source: null } and LayoutContainer { Children: [var first, .. var rest] })
        {
            // An anonymous box only belongs to such an element if all of its content does.
            var element = FindElementWithoutBox(first);
            return element is not null && rest.TrueForAll(child => FindElementWithoutBox(child) == element)
                ? element
                : null;
        }

        if (node.PseudoElement is CssPseudoElement.ScrollMarker)
        {
            // The mark is not at the place of its element.
            return null;
        }

        var isBeside = node.PseudoElement is null || ScrollMarkTargets.FindStart(node) is not null;
        var parent = isBeside
            ? node.Source?.GetComposedParent()
            : node.Source;
        return parent is null || parent == _container
            ? null
            : FindOutermostElementWithoutBox(parent);
    }

    // Neighbors have the same ancestors. The dictionary avoids a very long time for many boxes in
    // many nested elements.
    private Element? FindOutermostElementWithoutBox(Node start)
    {
        if (_outermostContainer != _container)
        {
            _outermostContainer = _container;
            _outermostElements.Clear();
        }

        var path = new Stack<Node>();
        Element? result = null;
        var node = start;
        while (node != _container && !_outermostElements.TryGetValue(node, out result))
        {
            path.Push(node);
            if (node.GetComposedParent() is not { } parent)
            {
                return null;
            }

            node = parent;
        }

        while (path.TryPop(out var ancestor))
        {
            if (result is null && ancestor is Element { RenderingData: ElementStyle { Style.Box.Display.IsContents: true } } element)
            {
                result = element;
            }

            _outermostElements.Add(ancestor, result);
        }

        return result;
    }

    private void AddText(LayoutText node, BlockText? block)
    {
        if (block is null || !node.IsVisible || !block.Ranges.TryGetValue(node, out var range))
        {
            return;
        }

        // Every line of a preformatted text is an element.
        var text = block.Content.Text;
        var start = range.Start;
        while (start < range.End)
        {
            var end = text.IndexOf(LineBreak, start, range.End - start);
            var pieceEnd = end < 0
                ? range.End
                : end;
            AddPiece(new TextPiece(node, new TextRange(start, pieceEnd)), text.AsSpan(start..pieceEnd));
            if (end >= 0)
            {
                CompleteText();
                Separate(LineBreak);
            }

            start = pieceEnd + 1;
        }
    }

    private void AddPiece(TextPiece piece, ReadOnlySpan<char> text)
    {
        if (text.IsEmpty)
        {
            return;
        }

        _isMarker = false;
        if (_pieces.Count == 0)
        {
            _pieceStart = _text.Length;
        }

        _pieces.Add(piece);
        _text.Append(text);
    }

    private void AddWords(LayoutNode node, string text)
    {
        if (text.Length > 0)
        {
            AddPiece(new TextPiece(node, default), $" {text} ");
        }
    }

    // A box starts or ends. The number of a list item waits for its text, which can be in another
    // box.
    private void EndText()
    {
        if (!_isMarker)
        {
            CompleteText();
        }
    }

    // The text before something else becomes an element, unless it is empty.
    private void CompleteText()
    {
        _isMarker = false;
        if (_pieces.Count == 0)
        {
            return;
        }

        var range = new TextRange(_pieceStart, _text.Length);
        if (!_isInRedundantLabel && !IsBlank(range))
        {
            _parent.Children.Add(new AccessibleElement(_pieces.ToImmutable(), range));
        }

        _pieces.Clear();
    }

    private bool IsBlank(TextRange range)
    {
        return AccessibleTree.IsBlank(_text.ToString(range.Start, range.End - range.Start));
    }

    // Boxes in a line are words of their own, and all others are on lines of their own.
    private void SeparateBox(LayoutNode? node)
    {
        if (node is LayoutBox box)
        {
            var separator = box is LayoutTableCell or { IsInlineLevel: true }
                ? ' '
                : LineBreak;
            Separate(separator);
        }
    }

    private void Separate(char separator)
    {
        if (!_isMarker && _text.Length > 0 && _text[^1] != LineBreak)
        {
            _text.Append(separator);
        }
    }

    // What is inside of an element or a box
    private sealed class Content
    {
        // Null for an element with "display: contents"
        public LayoutNode? Box { get; }

        public List<LayoutNode> Nodes { get; }

        public bool IsVisible { get; }

        public Content(LayoutNode box)
        {
            // The box of a missing image contains its alternative text, which is a name and not a
            // content.
            Box = box;
            Nodes = box is LayoutContainer { Source: not ImageElement } container
                ? container.Children
                : [];
            IsVisible = box.IsVisible;
        }

        public Content(Element element, List<LayoutNode> nodes)
        {
            Nodes = nodes;
            IsVisible = element.RenderingData is ElementStyle { Style.Text.Visibility: CssValueKeyword.Visible };
        }
    }

    // The characters of a block, and where each of its texts is in them
    private sealed class BlockText
    {
        public InlineContent Content { get; }

        public Dictionary<LayoutNode, TextRange> Ranges { get; } = [];

        public BlockText(InlineContent content)
        {
            Content = content;
            foreach (var item in content.Items)
            {
                if (item.Node is not LayoutText)
                {
                    continue;
                }

                Ranges[item.Node] = Ranges.TryGetValue(item.Node, out var range)
                    ? new TextRange(range.Start, item.End)
                    : new TextRange(item.Start, item.End);
            }
        }
    }
}
