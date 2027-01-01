using Avalonia;
using Avalonia.Input.TextInput;
using HyperText.Ui.Avalonia.Hosting;

namespace HyperText.Ui.Avalonia.Html;

// Connects the control with the input method of the platform.
internal sealed class HtmlInputClient : TextInputMethodClient
{
    private readonly HtmlControl _control;

    public override Visual TextViewVisual => _control;

    public override bool SupportsPreedit => true;

    public override bool SupportsSurroundingText => true;

    public override string SurroundingText => _control.Controller.FindSurroundingText(out _, out _);

    public override Rect CursorRectangle => ToolkitConverter.Convert(_control.Controller.LastCaretBounds);

    // The input method can only read the selection, because a paragraph is just a part of the
    // message.
    public override TextSelection Selection
    {
        get
        {
            _control.Controller.FindSurroundingText(out var start, out var end);
            return new TextSelection(start, end);
        }

        set
        {
        }
    }

    public HtmlInputClient(HtmlControl control)
    {
        _control = control;
    }

    public override void SetPreeditText(string? preeditText)
    {
        _control.Controller.SetComposition(preeditText ?? "");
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
