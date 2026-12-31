using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Style.Selectors;

// Which element the mouse points at, and which one it presses. The viewer changes this.
internal sealed class ElementStates
{
    // The states of scroll buttons and marks, and those of links that are scroll marks
    private readonly Dictionary<StyleTarget, PartState> _parts = [];

    // The number of columns after the last layout, for elements whose columns have scroll marks
    private readonly Dictionary<Element, int> _columnCounts = [];

    // What the mouse points at, and the field whose label is there
    public PointerTarget? Hovered { get; private set; }

    public HtmlElement? HoveredField { get; private set; }

    // The same for what the user presses
    public PointerTarget? Active { get; private set; }

    public HtmlElement? ActiveField { get; private set; }

    public PartFocus? PartFocus { get; set; }

    // The part of the current field that has the focus, for example the month of a date
    public StyleTarget? FocusedFieldPart { get; set; }

    // The option that the arrow keys have only gone to, but have not chosen
    public Element? CurrentOption { get; set; }

    // The elements that ":target" matches. There is at most one, except in a file whose elements
    // another document uses.
    public HashSet<Element> Targets { get; } = [];

    // The scroll button or mark that the mouse points at, the group around it, and the button or
    // mark that it presses
    public StyleTarget? HoveredPart { get; set; }

    public StyleTarget? HoveredGroup { get; set; }

    public StyleTarget? ActivePart { get; set; }

    // An element also has the state if one of its descendants does.
    public static bool Includes(Element element, Element? target)
    {
        for (Node? node = target; node is not null; node = node.GetComposedParent())
        {
            if (node == element)
            {
                return true;
            }
        }

        return false;
    }

    public void ChangeHovered(PointerTarget? target)
    {
        Hovered = target;
        HoveredField = FindLabeledField(target);
    }

    public void ChangeActive(PointerTarget? target)
    {
        Active = target;
        ActiveField = FindLabeledField(target);
    }

    // Whether the mouse points at an element, or at a part of a form field if there is a name.
    public bool IsHovered(Element element, string? part = null)
    {
        return Includes(element, part, Hovered, HoveredField);
    }

    public bool IsActive(Element element, string? part = null)
    {
        return Includes(element, part, Active, ActiveField);
    }

    private static bool Includes(Element element, string? part, PointerTarget? target, HtmlElement? labeledField)
    {
        return part is null
            ? element == labeledField || Includes(element, target?.Element)
            : target is not null && element == target.Element && target.Parts.Contains(part);
    }

    private static HtmlElement? FindLabeledField(PointerTarget? target)
    {
        for (Node? node = target?.Element; node is not null; node = node.GetComposedParent())
        {
            if (node is LabelElement label)
            {
                return label.Control;
            }
        }

        return null;
    }

    public PartState FindPart(StyleTarget target)
    {
        return _parts.GetValueOrDefault(target);
    }

    public int FindColumnCount(Element element)
    {
        return _columnCounts.GetValueOrDefault(element);
    }

    // The result is true if the number is a different one now.
    public bool ChangeColumnCount(Element element, int count)
    {
        var hasChanged = count != FindColumnCount(element);
        _columnCounts[element] = count;
        return hasChanged;
    }

    // Changes the states of a part that are in the mask. The result is true if any of them is a
    // different one now.
    public bool ChangePart(StyleTarget target, PartState mask, PartState state)
    {
        var previousState = FindPart(target);
        var newState = (previousState & ~mask) | (state & mask);
        if (newState == previousState)
        {
            return false;
        }

        if (newState is PartState.None)
        {
            _parts.Remove(target);
        }
        else
        {
            _parts[target] = newState;
        }

        return true;
    }
}
