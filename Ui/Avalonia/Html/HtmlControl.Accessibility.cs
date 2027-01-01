using System.Linq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.VisualTree;
using HyperText.Ui.Avalonia.Accessibility;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Accessibility;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Avalonia.Html;

// Screen readers and similar programs
public abstract partial class HtmlControl
{
    // The invisible controls for the elements of the message, or null until a program needs them
    private PeerLayer? _peerLayer;

    /// <summary>
    /// The words that a screen reader speaks in addition to the content of the message. A host
    /// replaces them to translate them.
    /// </summary>
    public SpokenLabels SpokenLabels
    {
        get => Controller.SpokenLabels;
        set => Controller.SpokenLabels = value;
    }

    // The place of a part of the page in the window
    internal Rect FindWindowBounds(ViewRect area)
    {
        return this.GetVisualAncestors().LastOrDefault() is { } root && this.TransformToVisual(root) is { } matrix
            ? ToolkitConverter.Convert(area).TransformToAABB(matrix)
            : default;
    }

    // Whether a part of the page is on the screen. Containers around the control can hide it.
    internal bool IsAreaVisible(ViewRect area)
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
        return new HtmlControlPeer(this, _peerLayer);
    }

    private void ArrangePeers(Size size)
    {
        _peerLayer?.Measure(size);
        _peerLayer?.Arrange(new Rect(size));
    }
}
