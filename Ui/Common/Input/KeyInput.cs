namespace HyperText.Ui.Common.Input;

// A key that the user presses or releases. The text that it produces arrives separately.
internal sealed class KeyInput
{
    public InputKey Key { get; }

    public InputModifiers Modifiers { get; }

    public KeyInput(InputKey key, InputModifiers modifiers = InputModifiers.None)
    {
        Key = key;
        Modifiers = modifiers;
    }
}
