using Avalonia;
using Avalonia.Input.TextInput;

namespace Std.Html.Controls.Editor;

// Connects the editor with the input method of the platform.
internal sealed class EditorInputClient : TextInputMethodClient
{
    private readonly HtmlEditor _editor;

    public override Visual TextViewVisual => _editor;

    public override bool SupportsPreedit => true;

    public override bool SupportsSurroundingText => true;

    public override string SurroundingText => _editor.FindSurroundingText(out _, out _);

    public override Rect CursorRectangle => _editor.LastCaretBounds;

    // The input method can only read the selection, because a paragraph is just a part of the message.
    public override TextSelection Selection
    {
        get
        {
            _editor.FindSurroundingText(out var start, out var end);
            return new TextSelection(start, end);
        }

        set
        {
        }
    }

    public EditorInputClient(HtmlEditor editor)
    {
        _editor = editor;
    }

    public override void SetPreeditText(string? preeditText)
    {
        _editor.SetComposition(preeditText ?? "");
    }

    // The candidates appear beside the caret, so the input method has to know where it is.
    public void ReportCaret()
    {
        RaiseCursorRectangleChanged();
        RaiseSurroundingTextChanged();
        RaiseSelectionChanged();
    }
}
