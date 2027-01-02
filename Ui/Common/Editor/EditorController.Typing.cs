using System;
using HyperText.Editing.Typing;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Editor;

// What happens while the user types: automatic changes, and suggestions by the host.
public partial class EditorController
{
    // Whether the last action has added or removed text, so an address before the caret can be a
    // new one.
    private bool _hasNewText;

    internal AutomaticFormats AutomaticFormats
    {
        get => _options.AutomaticFormats;
        set => _options.AutomaticFormats = value;
    }

    internal bool AcceptsTab { get; set; } = true;

    internal ViewRect? CaretBounds => _blinkingCaret.List is not null && Document?.Selection.IsCollapsed is true
        ? LastCaretBounds
        : null;

    internal bool IsEmpty => _editor?.IsEmpty is not false;

    internal event EventHandler<TextTypedEventArgs>? TextTyped;

    internal event EventHandler? ContentChanged;

    internal string GetTextBeforeCaret(int maximumLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumLength);
        var text = _editor?.GetTextBeforeCaret() ?? "";
        return text[^Math.Min(maximumLength, text.Length)..];
    }

    internal bool CompleteLink()
    {
        return Run(static editor => editor.CompleteLink());
    }

    internal string GetPlainText()
    {
        return _editor?.CreatePlainText(true) ?? "";
    }

    // The caret has its new place after the layout, which comes before the next key.
    private void ReportTypedText(string text)
    {
        if (TextTyped is not null)
        {
            Host.Post(() => TextTyped?.Invoke(this, new TextTypedEventArgs(text)), PostPriority.Loaded);
        }
    }

    // An address that the user has just typed is complete when the user leaves the message.
    private void CompleteNewText()
    {
        if (_hasNewText)
        {
            CompleteLink();
        }
    }
}
