using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace HyperText.Controls.Accessibility;

// An invisible control inside of the message. Avalonia only finds the place on the screen for
// elements of a control, and only a control can have the focus.
internal sealed class PeerOwner : Control
{
    // How many elements belong to the control. The control can disappear together with the last one
    // of them.
    public int PeerCount { get; set; }

    // The element that a screen reader announces while the control has the focus, or null if the
    // control only serves as an owner.
    public ElementPeer? FocusPeer { get; set; }

    // The place in the message, so that containers scroll there
    public Rect Area { get; set; }

    public PeerOwner()
    {
        IsHitTestVisible = false;
        IsTabStop = false;
        FocusAdorner = null;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return (AutomationPeer?)FocusPeer ?? new NoneAutomationPeer(this);
    }
}
