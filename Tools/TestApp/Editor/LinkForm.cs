using Avalonia.Controls;
using HyperText.Controls.Editor;
using HyperText.Editing.Commands;

namespace HyperText.TestApp.Editor;

// Has fields for the address and the text of a link.
internal sealed class LinkForm : FlyoutForm
{
    private readonly HtmlEditor _editor;
    private readonly TextBox _address;
    private readonly TextBox _text;
    private readonly Button _removeButton;

    // The text before the user has changed it
    private string _oldText = "";

    public LinkForm(HtmlEditor editor)
    {
        _editor = editor;
        _address = AddField("Address, such as example.com", Confirm);
        _text = AddField("Text (optional)", Confirm);
        _removeButton = CreateButton("Remove link", () => Run(EditCommands.RemoveLink));
        AddRow(CreateButton("Set link", Confirm), _removeButton);
    }

    protected override void Update()
    {
        _address.Text = _editor.State?.Text.Link ?? "";
        _oldText = (_editor.State?.Text.LinkText ?? _editor.SelectedText).ReplaceLineEndings(" ");
        _text.Text = _oldText;
        _removeButton.IsEnabled = _editor.CanExecute(EditCommands.RemoveLink);
        _address.Focus();
    }

    private void Confirm()
    {
        if (_address.Text is not { } address || !EditCommands.IsLinkAddress(address))
        {
            _address.Focus();
            return;
        }

        // The same text keeps its formats.
        var text = _text.Text == _oldText
            ? null
            : _text.Text;
        Run(EditCommands.SetLink(address, text));
    }

    private void Run(EditCommand command)
    {
        Hide();
        _editor.Execute(command);
        _editor.Focus();
    }
}
