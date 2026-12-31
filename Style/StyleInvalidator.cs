using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Style.Rules;
using HyperText.Style.Selectors;

namespace HyperText.Style;

// Remembers which elements a change of the document can affect. Each entry stands for a whole
// subtree.
internal sealed class StyleInvalidator : DocumentObserver
{
    private readonly StyleEngine _engine;
    private readonly HashSet<Element> _roots = [];

    // Nodes that left their parent. Most of them are somewhere else in the document shortly after
    // that.
    private readonly List<Node> _removedNodes = [];
    private bool _isAllMarked = true;

    public bool HasMarks => _isAllMarked || _roots.Count > 0;

    public StyleInvalidator(StyleEngine engine)
    {
        _engine = engine;
    }

    public void MarkAll()
    {
        _isAllMarked = true;
    }

    // Marks an element with everything in it.
    public void Mark(Element element)
    {
        _roots.Add(element);
    }

    // Marks everything that the change from one mouse target to another can affect. The ancestors
    // that both have in common stay as they are.
    public void MarkTargets(PointerTarget? previous, PointerTarget? current)
    {
        if (previous is not null && previous.Element == current?.Element)
        {
            // The mouse is still at this form field, but at another part of it.
            MarkForState(previous.Element);
            return;
        }

        MarkTarget(previous?.Element, current?.Element);
        MarkTarget(current?.Element, previous?.Element);
    }

    // Marks the link or button that contains the element, if there is one.
    public void MarkPressedControl(Element? target)
    {
        for (Node? node = target; node is not null; node = node.GetComposedParent())
        {
            if (node is AnchorElement or ButtonElement or InputElement)
            {
                MarkForState((Element)node);
                return;
            }
        }
    }

    // Marks the element if it is a field that can have small buttons.
    public void MarkHoveredField(Element? target)
    {
        if (target is InputElement field)
        {
            MarkForState(field);
        }
    }

    private void MarkTarget(Element? target, Element? other)
    {
        Element? highest = null;
        for (Node? node = target; node is not null; node = node.GetComposedParent())
        {
            if (node is Element element && !ElementStates.Includes(element, other))
            {
                highest = element;
            }
        }

        if (highest is not null)
        {
            MarkForState(highest);
        }
    }

    // The highest marked elements, which are not marked anymore after this.
    public List<Element> UnmarkRoots(Document document)
    {
        ClearRemovedNodes();
        var roots = new List<Element>();
        if (_isAllMarked)
        {
            if (document.DocumentElement is { } root)
            {
                roots.Add(root);
            }
        }
        else
        {
            foreach (var element in _roots)
            {
                if (!element.IsConnected || !IsParentStyled(element))
                {
                    // The old style is wrong in the new place, and nobody needs another one yet.
                    StyleEngine.ClearStyles(element);
                }
                else if (!HasMarkedAncestor(element))
                {
                    roots.Add(element);
                }
            }
        }

        _isAllMarked = false;
        _roots.Clear();
        return roots;
    }

    protected internal override void NotifyNodesInserted(ContainerNode parent, Node first, Node last)
    {
        ElementStyle.InvalidateLayout(parent);
        InvalidateOperators(parent);
        for (var node = first; node is not null; node = node.NextSibling)
        {
            // The new place can be another kind of container.
            if (node.RenderingData is ElementStyle { LayoutData: { } data })
            {
                data.IsOutdated = true;
            }

            if (node == last)
            {
                break;
            }
        }

        for (var node = first; node is not null; node = node.NextSibling)
        {
            if (IsStyleSheet(parent) || AffectsAll(node))
            {
                _engine.InvalidateSheets();
                return;
            }

            if (node is Element element)
            {
                _roots.Add(element);
            }

            if (node == last)
            {
                break;
            }
        }

        MarkForContent(parent);
    }

    protected internal override void NotifyNodesRemoved(ContainerNode parent, ReadOnlySpan<Node> nodes, Node? previous, Node? next)
    {
        ElementStyle.InvalidateLayout(parent);
        InvalidateOperators(parent);
        _removedNodes.AddRange(nodes);
        foreach (var node in nodes)
        {
            if (IsStyleSheet(parent) || AffectsAll(node))
            {
                _engine.InvalidateSheets();
                return;
            }
        }

        MarkForContent(parent);
    }

    // The space around an operator in a formula depends on whether other elements are before and
    // after it.
    private static void InvalidateOperators(ContainerNode parent)
    {
        if (parent is not MathMlElement)
        {
            return;
        }

        for (var child = parent.FirstChild; child is not null; child = child.NextSibling)
        {
            if (child is MathMlElement { Name.LocalName: "mo" })
            {
                ElementStyle.InvalidateLayout(child);
            }
        }
    }

    protected internal override void NotifyAttributesChanged(Element element, AttributeSet previous)
    {
        ElementStyle.InvalidateLayout(element);
        if (element is BaseElement || StyleRules.AffectsAll(element))
        {
            _engine.InvalidateSheets();
            return;
        }

        if (element is BodyElement)
        {
            _engine.InvalidateLinkColors();
        }

        MarkPicture(element.Parent);
        MarkForState(element);
    }

    // The elements beside an image can define its size.
    private void MarkPicture(ContainerNode? parent)
    {
        if (parent is PictureElement picture)
        {
            _roots.Add(picture);
        }
    }

    protected internal override void NotifyTextChanged(CharacterData node, int offset, string removedText, int insertedLength)
    {
        ElementStyle.InvalidateLayout(node);
        if (node.Parent is not null && IsStyleSheet(node.Parent))
        {
            _engine.InvalidateSheets();
        }
        else if (node.Parent is not null && (HasFeature(SelectorFeatures.Content) || HasAutomaticDirection(node)))
        {
            MarkForContent(node.Parent);
        }
    }

    protected internal override void NotifyStateChanged(Element element)
    {
        ElementStyle.InvalidateLayout(element);
        MarkForState(element);
    }

    protected internal override void NotifyFocusChanged(Element? previous, Element? current)
    {
        // The field with the focus displays its whole text, even if its style cuts off long lines.
        // So it needs another box.
        if (previous is TextFieldElement)
        {
            ElementStyle.InvalidateLayout(previous);
        }

        if (current is TextFieldElement)
        {
            ElementStyle.InvalidateLayout(current);
        }

        if (HasFeature(SelectorFeatures.Focus))
        {
            _isAllMarked = true;
            return;
        }

        // The default style sheet only draws a line around the element.
        if (previous is not null)
        {
            _roots.Add(previous);
        }

        if (current is not null)
        {
            _roots.Add(current);
        }
    }

    protected internal override void NotifyShadowRootAttached(Element host)
    {
        ElementStyle.InvalidateLayout(host);
        _roots.Add(host);
    }

    // The history of an editor can keep removed nodes for a long time. Otherwise, they would keep
    // an old layout, too.
    private void ClearRemovedNodes()
    {
        foreach (var node in _removedNodes)
        {
            if (!node.IsConnected)
            {
                StyleEngine.ClearStyles(node);
            }
        }

        _removedNodes.Clear();
    }

    private bool HasFeature(SelectorFeatures feature)
    {
        return (_engine.Features & feature) != 0;
    }

    // Other content can also change the direction of an ancestor, or the elements that a selector
    // such as ":empty" matches.
    private void MarkForContent(ContainerNode parent)
    {
        MarkPicture(parent);
        if (HasFeature(SelectorFeatures.Relatives))
        {
            _isAllMarked = true;
        }
        else if (FindAutomaticDirection(parent) is { } ancestor)
        {
            _roots.Add(ancestor);
        }
        else if (HasFeature(SelectorFeatures.Siblings | SelectorFeatures.Content))
        {
            Mark(parent);
        }
        else if (parent is ShadowRoot { Host: { } host })
        {
            _roots.Add(host);
        }
    }

    // The attributes and the state of an element can affect its descendants, and its neighbors if
    // there are such selectors.
    public void MarkForState(Element element)
    {
        if (HasFeature(SelectorFeatures.Relatives))
        {
            _isAllMarked = true;
        }
        else if (HasFeature(SelectorFeatures.Siblings) && element.Parent is not null)
        {
            Mark(element.Parent);
        }
        else
        {
            _roots.Add(element);
        }
    }

    private void Mark(ContainerNode node)
    {
        switch (node)
        {
            case Element element:
                _roots.Add(element);
                break;
            case ShadowRoot { Host: { } host }:
                _roots.Add(host);
                break;
            default:
                _isAllMarked = true;
                break;
        }
    }

    private static bool HasAutomaticDirection(CharacterData node)
    {
        return node.Parent is not null && FindAutomaticDirection(node.Parent) is not null;
    }

    // The outermost ancestor whose direction comes from its text.
    private static Element? FindAutomaticDirection(ContainerNode node)
    {
        Element? result = null;
        for (Node? current = node; current is not null; current = current.ParentOrHost)
        {
            if (current is HtmlElement element && (element.TextDirection is "auto" || element.Tag is HtmlTag.Bdi))
            {
                result = element;
            }
        }

        return result;
    }

    private static bool IsStyleSheet(Node node)
    {
        return node is Element element && StyleRules.IsStyleSheet(element);
    }

    // Whether a style sheet or the like is in a part of the document.
    private static bool AffectsAll(Node node)
    {
        if (node is Element element && StyleRules.AffectsAll(element))
        {
            return true;
        }

        if (node is ContainerNode container)
        {
            foreach (var descendant in container.Descendants)
            {
                if (descendant is Element inner && StyleRules.AffectsAll(inner))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool HasMarkedAncestor(Element element)
    {
        for (var ancestor = element.GetComposedParent(); ancestor is not null; ancestor = ancestor.GetComposedParent())
        {
            if (ancestor is Element parent && _roots.Contains(parent))
            {
                return true;
            }
        }

        return false;
    }

    // An element inside of one that is not displayed does not need a style yet.
    private static bool IsParentStyled(Element element)
    {
        return element.GetComposedParent() switch
        {
            Element parent => parent.RenderingData is ElementStyle { Style.Box.Display.IsNone: false },
            Document => true,
            _ => false,
        };
    }
}
