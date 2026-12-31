namespace HyperText.Dom.Events;

/// <summary>The user pressed or released a key.</summary>
public class KeyboardEvent : InputDeviceEvent
{
    /// <summary>What the key means, such as <c>a</c>, <c>A</c> or <c>Enter</c>.</summary>
    public string Key { get; private set; } = "";

    /// <summary>
    /// The place of the key on the keyboard, such as <c>KeyA</c>, whatever its meaning is.
    /// </summary>
    public string Code { get; private set; } = "";

    /// <summary>Which one of several keys with the same meaning it is.</summary>
    public KeyLocation Location { get; private set; }

    /// <summary>Whether the event comes from a key that stayed pressed.</summary>
    public bool IsRepeat { get; private set; }

    /// <summary>Whether an input method was composing a text.</summary>
    public bool IsComposing { get; private set; }

    /// <summary>The number of the character, for old code.</summary>
    public int CharacterCode { get; private set; }

    /// <summary>The number of the key, for old code.</summary>
    public int KeyCode { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public KeyboardEvent(string type, KeyboardEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new KeyboardEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is KeyboardEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(KeyboardEventOptions options)
    {
        Key = options.Key;
        Code = options.Code;
        Location = options.Location;
        IsRepeat = options.IsRepeat;
        IsComposing = options.IsComposing;
        CharacterCode = options.CharacterCode;
        KeyCode = options.KeyCode;
    }
}
