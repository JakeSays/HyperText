using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace HyperText.Ui.Avalonia.Accessibility;

// The container for the invisible controls inside the message. It only exists while a screen
// reader or a similar program is active.
internal sealed class PeerLayer : Control
{
    public PeerLayer()
    {
        IsHitTestVisible = false;
    }

    public void Add(PeerOwner owner)
    {
        VisualChildren.Add(owner);
    }

    public void Remove(PeerOwner owner)
    {
        VisualChildren.Remove(owner);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in VisualChildren)
        {
            ((PeerOwner)child).Measure(availableSize);
        }

        return default;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in VisualChildren)
        {
            var owner = (PeerOwner)child;
            owner.Arrange(owner.Area);
        }

        return finalSize;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new NoneAutomationPeer(this);
    }
}
