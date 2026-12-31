using System;
using System.Collections.Immutable;
using System.Globalization;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

// A button of "::scroll-button()", a mark of "::scroll-marker", or the group of the marks, as
// selectors see it
internal sealed class ScrollControl
{
    // The buttons in the order of their boxes
    public static readonly ImmutableArray<CssPseudoElement> Buttons =
    [
        CssPseudoElement.ScrollButtonBlockStart,
        CssPseudoElement.ScrollButtonInlineStart,
        CssPseudoElement.ScrollButtonInlineEnd,
        CssPseudoElement.ScrollButtonBlockEnd,
    ];

    private readonly PartState _state;

    // The direction of the element that scrolls
    private readonly CssWritingDirection _direction;

    // One of the four buttons, the mark or the group
    public CssPseudoElement PseudoElement { get; }

    // The word "column" for the mark of a column, or null
    public CssPseudoElement? Owner { get; }

    public ScrollControl(CssPseudoElement pseudoElement, CssPseudoElement? owner, PartState state, CssWritingDirection direction)
    {
        PseudoElement = pseudoElement;
        Owner = owner;
        _state = state;
        _direction = direction;
    }

    // Describes a button, a mark or a group of an element for the style engine. The mark of a
    // column has its number.
    public static StyleTarget CreateTarget(Element element, CssPseudoElement pseudoElement, int? columnIndex = null)
    {
        return columnIndex is { } index
            ? new StyleTarget(element, pseudoElement, index.ToString(CultureInfo.InvariantCulture), CssPseudoElement.Column)
            : new StyleTarget(element, pseudoElement, FindName(pseudoElement));
    }

    public static string FindName(CssPseudoElement pseudoElement)
    {
        switch (pseudoElement)
        {
            case CssPseudoElement.ScrollMarker:
                return "scroll-marker";
            case CssPseudoElement.ScrollMarkerGroup:
                return "scroll-marker-group";
            case CssPseudoElement.ScrollButtonBlockStart:
            case CssPseudoElement.ScrollButtonInlineStart:
            case CssPseudoElement.ScrollButtonInlineEnd:
            case CssPseudoElement.ScrollButtonBlockEnd:
                return "scroll-button";
            default:
                throw new ArgumentOutOfRangeException(nameof(pseudoElement), pseudoElement, "This is not a scroll button or mark.");
        }
    }

    // Whether a selector is for a button, a mark or a group.
    public static bool IsControl(CssPseudoElement pseudoElement)
    {
        return pseudoElement is CssPseudoElement.ScrollButton or CssPseudoElement.ScrollMarker or CssPseudoElement.ScrollMarkerGroup || IsButton(pseudoElement);
    }

    // Whether this is one of the four boxes.
    public static bool IsButton(CssPseudoElement pseudoElement)
    {
        return pseudoElement is CssPseudoElement.ScrollButtonBlockStart
            or CssPseudoElement.ScrollButtonInlineStart
            or CssPseudoElement.ScrollButtonInlineEnd
            or CssPseudoElement.ScrollButtonBlockEnd;
    }

    // The side of the screen toward which a button scrolls. The direction is that of the element
    // with the content.
    public static CssLogicalSide FindSide(CssPseudoElement button, CssWritingDirection direction)
    {
        var side = button switch
        {
            CssPseudoElement.ScrollButtonBlockStart => CssLogicalSide.BlockStart,
            CssPseudoElement.ScrollButtonInlineStart => CssLogicalSide.InlineStart,
            CssPseudoElement.ScrollButtonInlineEnd => CssLogicalSide.InlineEnd,
            CssPseudoElement.ScrollButtonBlockEnd => CssLogicalSide.BlockEnd,
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, "This is not a scroll button."),
        };
        return direction.Resolve(side);
    }

    public static CssLogicalSide FindSide(StyleTarget button)
    {
        var direction = button.Element.RenderingData is ElementStyle style
            ? style.Style.Direction
            : default;
        return FindSide(button.PseudoElement!.Value, direction);
    }

    // Whether the pseudo-element of a selector stands for this control. The argument of a button
    // can be a direction or "*".
    public bool Matches(CssPseudoElementSelector selector)
    {
        if (selector.PseudoElement is not CssPseudoElement.ScrollButton)
        {
            return selector.PseudoElement == PseudoElement;
        }

        return IsButton(PseudoElement) && (selector.IsUniversal || FindSide(selector.Arguments[0]) == FindSide(PseudoElement, _direction));
    }

    public bool Matches(CssPseudoClass pseudoClass)
    {
        return pseudoClass switch
        {
            CssPseudoClass.Hover => Includes(PartState.Hovered),
            CssPseudoClass.Active => Includes(PartState.Active),
            CssPseudoClass.Focus => Includes(PartState.Focused),
            CssPseudoClass.FocusVisible => Includes(PartState.FocusVisible),
            CssPseudoClass.FocusWithin => Includes(PartState.Focused | PartState.FocusWithin),
            CssPseudoClass.Disabled => Includes(PartState.Disabled),
            CssPseudoClass.Enabled => !Includes(PartState.Disabled),
            CssPseudoClass.TargetCurrent => Includes(PartState.Current),
            CssPseudoClass.TargetBefore => Includes(PartState.BeforeCurrent),
            CssPseudoClass.TargetAfter => Includes(PartState.AfterCurrent),
            _ => false,
        };
    }

    private bool Includes(PartState states)
    {
        return (_state & states) != 0;
    }

    private CssLogicalSide FindSide(string argument)
    {
        return argument.ToLowerInvariant() switch
        {
            "up" => CssLogicalSide.Top,
            "right" => CssLogicalSide.Right,
            "down" => CssLogicalSide.Bottom,
            "left" => CssLogicalSide.Left,
            "block-start" => _direction.Resolve(CssLogicalSide.BlockStart),
            "block-end" => _direction.Resolve(CssLogicalSide.BlockEnd),
            "inline-start" => _direction.Resolve(CssLogicalSide.InlineStart),
            "inline-end" => _direction.Resolve(CssLogicalSide.InlineEnd),
            _ => throw new ArgumentOutOfRangeException(nameof(argument), argument, "The word is not a direction."),
        };
    }
}
