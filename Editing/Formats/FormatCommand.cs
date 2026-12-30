using HyperText.Editing.Commands;

namespace HyperText.Editing.Formats;

// Sets a format for the selected text, or for the text that the user types next.
internal sealed class FormatCommand : ContentCommand
{
    private readonly CharacterFormat _format;
    private readonly string? _value;

    // Whether the command removes the format from a text that already has it.
    private readonly bool _isToggle;

    public FormatCommand(CharacterFormat format, string? value, bool isToggle)
    {
        _format = format;
        _value = value;
        _isToggle = isToggle;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return 1;
    }

    protected override void Change(EditSession session)
    {
        var isOn = _isToggle && new FormatReader(session).FindState(_format, _format.Normalize(_value)) is FormatState.On;
        var newValue = isOn
            ? null
            : _value;
        new FormatEditor(session).Apply(_format, newValue);
    }
}
