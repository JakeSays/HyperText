namespace HyperText.Ui.Common.Accessibility;

// The state of an element at the time of the last update, which programs know about. The document
// only contains the current state.
internal sealed class ElementState
{
    public bool IsSelected { get; }

    // Null for elements that are never on or off
    public CheckState? CheckState { get; }

    // Null for elements that never expand
    public bool? IsExpanded { get; }

    // Null for everything except text fields and lists
    public string? Value { get; }

    // Null for elements that do not contain a number
    public double? Number { get; }

    public ElementState(bool isSelected, CheckState? checkState, bool? isExpanded, string? value, double? number)
    {
        IsSelected = isSelected;
        CheckState = checkState;
        IsExpanded = isExpanded;
        Value = value;
        Number = number;
    }
}
