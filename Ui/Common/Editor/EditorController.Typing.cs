using System;
using HyperText.Editing.Typing;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Editor;

// What happens while the user types: automatic changes, and suggestions by the host.
internal partial class EditorController
{
    // Whether the last action has added or removed text, so an address before the caret can be a
    // new one.
    private bool _hasNewText;

    public AutomaticFormats AutomaticFormats
    {
        get => _options.AutomaticFormats;
        set => _options.AutomaticFormats = value;
    }

    public bool AcceptsTab { get; set; } = true;

    public ViewRect? CaretBounds => _blinkingCaret.List is not null && Document?.Selection.IsCollapsed is true
        ? LastCaretBounds
        : null;

    public bool IsEmpty => _editor?.IsEmpty is not false;

    public event EventHandler<TextTypedEventArgs>? TextTyped;

    public event EventHandler? ContentChanged;

    public string GetTextBeforeCaret(int maximumLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumLength);
        var text = _editor?.GetTextBeforeCaret() ?? "";
        return text[^Math.Min(maximumLength, text.Length)..];
    }

    public bool CompleteLink()
    {
        return Run(static editor => editor.CompleteLink());
    }

    public string GetPlainText()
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
