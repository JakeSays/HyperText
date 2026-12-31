using HyperText.Css;
using HyperText.Dom;

namespace HyperText.Style.Anchors;

// A function such as "anchor(--menu bottom)" in the value of a property.
internal readonly struct AnchorQuery
{
    // One of the physical properties, such as "left" or "width"
    public CssPropertyId Property { get; }

    // Whether the result is the size of the anchor, and not the place of a side.
    public bool IsSize { get; }

    // The name of the anchor, or null for the default one
    public string? Name { get; }

    // The shadow root with the style sheet, or null for the document
    public ShadowRoot? Tree { get; }

    // The word for the side or for the size. It is null for a percentage, and for the size that
    // belongs to the property.
    public CssValueKeyword? Side { get; }

    // The place between the start and the end. It only counts if the word is missing.
    public float Percentage { get; }

    public AnchorQuery(CssPropertyId property, bool isSize, string? name, ShadowRoot? tree, CssValueKeyword? side, float percentage)
    {
        Property = property;
        IsSize = isSize;
        Name = name;
        Tree = tree;
        Side = side;
        Percentage = percentage;
    }
}
