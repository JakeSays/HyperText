using System;

namespace HyperText.Ui.Common.Editor;

/// <summary>Information about the text that the user has typed.</summary>
public sealed class TextTypedEventArgs : EventArgs
{
    /// <summary>
    /// The new text. It usually is a single character, but input methods and emoji pickers can add
    /// several of them at once.
    /// </summary>
    public string Text { get; }

    internal TextTypedEventArgs(string text)
    {
        Text = text;
    }
}
