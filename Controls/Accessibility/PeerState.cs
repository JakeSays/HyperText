using Avalonia.Automation;
using Avalonia.Automation.Provider;

namespace HyperText.Controls.Accessibility;

// The state of an element at the time of the last update, which programs know about. The document
// only contains the current state.
internal sealed class PeerState
{
    public bool IsSelected { get; }

    // Null for elements that are never on or off
    public ToggleState? ToggleState { get; }

    // Null for elements that never expand
    public ExpandCollapseState? ExpandState { get; }

    // Null for everything except text fields and lists
    public string? Value { get; }

    // Null for elements that do not contain a number
    public double? Number { get; }

    public PeerState(bool isSelected, ToggleState? toggleState, ExpandCollapseState? expandState, string? value, double? number)
    {
        IsSelected = isSelected;
        ToggleState = toggleState;
        ExpandState = expandState;
        Value = value;
        Number = number;
    }
}
