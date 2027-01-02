namespace HyperText.Ui.Common.Input;

/// <summary>
/// A key that the user presses or releases. The text that it produces arrives separately.
/// </summary>
public sealed class KeyInput
{
    /// <summary>The key.</summary>
    public InputKey Key { get; }

    /// <summary>The other keys that the user holds down, such as Control.</summary>
    public InputModifiers Modifiers { get; }

    /// <summary>Creates a description of a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The other keys that the user holds down.</param>
    public KeyInput(InputKey key, InputModifiers modifiers = InputModifiers.None)
    {
        Key = key;
        Modifiers = modifiers;
    }
}
