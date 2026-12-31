using System.Collections.Immutable;

namespace HyperText.Dom.Events;

/// <summary>
/// The user changes a form field or an editable text. The event <c>beforeinput</c> comes before the
/// change and can prevent it, and <c>input</c> comes after it.
/// </summary>
public class InputEvent : UiEvent
{
    /// <summary>The new text, or null if the change does not insert plain text.</summary>
    public string? Data { get; private set; }

    /// <summary>Whether an input method is composing the text.</summary>
    public bool IsComposing { get; private set; }

    /// <summary>
    /// The kind of change, such as <c>insertText</c> or <c>deleteContentBackward</c>.
    /// </summary>
    public string InputType { get; private set; } = "";

    /// <summary>The content that is pasted or dropped, or null.</summary>
    public DataTransfer? DataTransfer { get; private set; }

    /// <summary>The parts of the document that the change concerns.</summary>
    public ImmutableArray<StaticDomRange> TargetRanges { get; private set; }

    /// <summary>Creates an event.</summary>
    /// <param name="type">The type.</param>
    /// <param name="options">The other properties, or null for the default values.</param>
    public InputEvent(string type, InputEventOptions? options = null)
        : base(type, options)
    {
        SetOwnValues(options ?? new InputEventOptions());
    }

    private protected override void SetValues(EventOptions options)
    {
        base.SetValues(options);
        if (options is InputEventOptions values)
        {
            SetOwnValues(values);
        }
    }

    private void SetOwnValues(InputEventOptions options)
    {
        Data = options.Data;
        IsComposing = options.IsComposing;
        InputType = options.InputType;
        DataTransfer = options.DataTransfer;
        TargetRanges = options.TargetRanges;
    }
}
