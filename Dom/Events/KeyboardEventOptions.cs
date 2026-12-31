namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="KeyboardEvent" />.</summary>
public sealed class KeyboardEventOptions : InputDeviceEventOptions
{
    /// <summary>What the key means, such as <c>a</c>, <c>A</c> or <c>Enter</c>.</summary>
    public string Key { get; set; } = "";

    /// <summary>
    /// The place of the key on the keyboard, such as <c>KeyA</c>, whatever its meaning is.
    /// </summary>
    public string Code { get; set; } = "";

    /// <summary>Which one of several keys with the same meaning it is.</summary>
    public KeyLocation Location { get; set; }

    /// <summary>Whether the event comes from a key that stays pressed.</summary>
    public bool IsRepeat { get; set; }

    /// <summary>Whether an input method is composing a text.</summary>
    public bool IsComposing { get; set; }

    /// <summary>The number of the character, for old code.</summary>
    public int CharacterCode { get; set; }

    /// <summary>The number of the key, for old code.</summary>
    public int KeyCode { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public KeyboardEventOptions()
    {
    }
}
