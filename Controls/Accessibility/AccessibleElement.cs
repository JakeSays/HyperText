using System.Collections.Generic;
using System.Collections.Immutable;
using Avalonia.Automation.Peers;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Positions;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Controls.Accessibility;

// A part of the message that a screen reader announces as a whole.
internal sealed class AccessibleElement
{
    public ElementRole Role { get; }

    // The element in the document. A text has the node with its first characters.
    public Node? Node { get; }

    public Element? Element => Role is ElementRole.Text || Part is not null
        ? null
        : Node as Element;

    // The scroll button, the scroll mark or the group of marks, or null for everything that is in
    // the document
    public StyleTarget? Part { get; }

    // The states of the part at the time of the last layout
    public PartState PartState { get; }

    // What gets the focus or a click, or null for a text
    public StyleTarget? Target => Element is { } element
        ? new StyleTarget(element)
        : Part;

    // The box on the page, or null for a text
    public LayoutNode? Box { get; }

    // The pieces of a text. The list is empty for all other elements.
    public ImmutableArray<TextPiece> Pieces { get; }

    public ContentRange Content { get; set; }

    public List<AccessibleElement> Children { get; } = [];

    // From 1 to 9 for a heading, or else 0
    public int Level { get; set; }

    public AutomationLandmarkType? Landmark { get; set; }

    // Additional information, for example the long form of an abbreviation
    public string? Hint { get; set; }

    // The headers of a table cell
    public List<AccessibleElement> Headers { get; } = [];

    public AccessibleElement(ElementRole role, Node? node, LayoutNode? box)
    {
        Role = role;
        Node = node;
        Box = box;
        Pieces = [];
    }

    public AccessibleElement(ElementRole role, StyleTarget part, PartState partState, LayoutNode box)
        : this(role, part.Element, box)
    {
        Part = part;
        PartState = partState;
    }

    public AccessibleElement(ImmutableArray<TextPiece> pieces, TextRange characters)
    {
        Role = ElementRole.Text;
        Node = pieces[0].Node.Source;
        Pieces = pieces;
        Content = new ContentRange(characters, 0);
    }

    public override string ToString()
    {
        return $"{Role} {Node}";
    }
}
