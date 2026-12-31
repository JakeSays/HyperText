using System.Collections.Immutable;

namespace HyperText.Dom.Events;

/// <summary>The properties of a new <see cref="InputEvent" />.</summary>
public sealed class InputEventOptions : UiEventOptions
{
    /// <summary>The new text, or null if the change does not insert plain text.</summary>
    public string? Data { get; set; }

    /// <summary>Whether an input method is composing the text.</summary>
    public bool IsComposing { get; set; }

    /// <summary>
    /// The kind of change, such as <c>insertText</c> or <c>deleteContentBackward</c>.
    /// </summary>
    public string InputType { get; set; } = "";

    /// <summary>The content that is pasted or dropped, or null.</summary>
    public DataTransfer? DataTransfer { get; set; }

    /// <summary>The parts of the document that the change concerns.</summary>
    public ImmutableArray<StaticDomRange> TargetRanges { get; set; } = [];

    /// <summary>Creates options with the default values.</summary>
    public InputEventOptions()
    {
    }
}
