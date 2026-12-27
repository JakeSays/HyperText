using Avalonia.Controls;
using Std.Html.Controls.Editor;
using Std.Html.Editing.Commands;

namespace Std.Html.TestApp.Editor;

// Has a field for the first number of a list.
internal sealed class ListForm : FlyoutForm
{
    private const double MaximumNumber = 100_000;

    private readonly HtmlEditor _editor;
    private readonly NumericUpDown _number;
    private readonly Button _button;

    public ListForm(HtmlEditor editor)
    {
        _editor = editor;
        _number = CreateNumber("First number", MaximumNumber);
        _button = CreateButton("Set first number", Confirm);
        AddRow(_number, _button);
    }

    protected override void Update()
    {
        var number = _editor.State?.Paragraph.ListStart;
        _number.Value = number;
        _button.IsEnabled = number is not null;
        _number.Focus();
    }

    private void Confirm()
    {
        Hide();
        if (_number.Value is { } number)
        {
            _editor.Execute(EditCommands.SetListStart((int)number));
        }

        _editor.Focus();
    }
}
