using System.Linq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.VisualTree;
using Std.Html.Controls.Accessibility;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Geometry;
using Std.Html.Style;

namespace Std.Html.Controls.Messages;

// Screen readers and similar programs
public abstract partial class MessageControl
{
    // The invisible controls for the elements of the message, or null until a program needs them
    private PeerLayer? _peerLayer;

    /// <summary>
    /// The words that a screen reader speaks in addition to the content of the message. A host replaces them to translate them.
    /// </summary>
    public SpokenLabels SpokenLabels { get; set; } = new();

    // Whether the user can change the message.
    internal virtual bool IsEditable => false;

    // The link, the scroll button or a similar element with the focus, or null
    internal virtual StyleTarget? FocusedTarget => null;

    // The elements for a screen reader, or null until a program needs them
    private protected MessagePeer? Peer => ControlAutomationPeer.FromElement(this) as MessagePeer;

    // Creates the elements from the last layout. The result is null before the first message.
    internal AccessibleTree? CreateAccessibleTree()
    {
        return FindUpdatedPage() is { } page && ScrollMarks is { } marks
            ? AccessibleTreeBuilder.Build(page, marks, IsEditable)
            : null;
    }

    internal static string GetLinkAddress(Element link)
    {
        return GetAddress(link);
    }

    // Does what a click on a link, a scroll button or a scroll mark does.
    internal void ActivateTarget(StyleTarget target)
    {
        if (target.PseudoElement is null)
        {
            Activate(target.Element);
        }
        else
        {
            ActivatePart(target, true);
        }
    }

    // Whether the user can go there with the keyboard.
    internal virtual bool CanFocus(StyleTarget target)
    {
        return false;
    }

    // Puts the keyboard focus on a link, a scroll button or a similar element.
    internal virtual void FocusTarget(StyleTarget target)
    {
    }

    // Whether the user can work with a form field.
    internal virtual bool CanUseField(Element element)
    {
        return false;
    }

    // Replaces the text or the number in a form field as if the user had typed it.
    internal virtual void ChangeFieldValue(Element field, string value)
    {
    }

    internal virtual void ChooseOption(OptionElement option, OptionAction action)
    {
    }

    // Whether the popup of a list is visible.
    internal virtual bool IsListOpen(Element list)
    {
        return false;
    }

    // Opens or closes the popup of a list.
    internal virtual void ToggleList(Element list)
    {
    }

    // Opens or closes an element "details".
    internal virtual void ToggleDetails(Element element)
    {
    }

    // Replaces the whole message with a plain text.
    internal virtual void ReplaceText(string text)
    {
    }

    // Scrolls until the user can see a part of the page. The node is the innermost box around it.
    internal void ShowPageArea(LayoutNode? node, PaintRect area)
    {
        ShowPlace(node, FindBounds(area.ToPhysicalRect()));
    }

    // The place of a part of the page in the window
    internal Rect FindWindowBounds(PaintRect area)
    {
        return this.GetVisualAncestors().LastOrDefault() is { } root && this.TransformToVisual(root) is { } matrix
            ? FindBounds(area.ToPhysicalRect()).TransformToAABB(matrix)
            : default;
    }

    // Whether a part of the page is on the screen. Containers around the control can hide it.
    internal bool IsAreaVisible(PaintRect area)
    {
        return IsEffectivelyVisible
            && this.GetTransformedBounds() is { } bounds
            && bounds.Clip.Intersects(FindWindowBounds(area));
    }

    /// <summary>Creates the object that screen readers get the message from.</summary>
    /// <returns>The object.</returns>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        _peerLayer = new PeerLayer();
        VisualChildren.Add(_peerLayer);
        return new MessagePeer(this, _peerLayer);
    }

    private void ArrangePeers(Size size)
    {
        _peerLayer?.Measure(size);
        _peerLayer?.Arrange(new Rect(size));
    }
}
