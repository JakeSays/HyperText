using Avalonia;
using Avalonia.Input.TextInput;

namespace Std.Html.Controls.Messages;

// Connects the control with the input method of the platform.
internal sealed class MessageInputClient : TextInputMethodClient
{
    private readonly MessageControl _control;

    public override Visual TextViewVisual => _control;

    public override bool SupportsPreedit => true;

    public override bool SupportsSurroundingText => true;

    public override string SurroundingText => _control.FindSurroundingText(out _, out _);

    public override Rect CursorRectangle => _control.LastCaretBounds;

    // The input method can only read the selection, because a paragraph is just a part of the message.
    public override TextSelection Selection
    {
        get
        {
            _control.FindSurroundingText(out var start, out var end);
            return new TextSelection(start, end);
        }

        set
        {
        }
    }

    public MessageInputClient(MessageControl control)
    {
        _control = control;
    }

    public override void SetPreeditText(string? preeditText)
    {
        _control.SetComposition(preeditText ?? "");
    }

    // The user works with another text now.
    public void Reset()
    {
        RequestReset();
    }

    // The candidates appear beside the caret, so the input method has to know where it is.
    public void ReportCaret()
    {
        RaiseCursorRectangleChanged();
        RaiseSurroundingTextChanged();
        RaiseSelectionChanged();
    }
}
