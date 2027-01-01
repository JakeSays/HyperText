using Avalonia.Controls;
using HyperText.Editing.Commands;
using HyperText.Ui.Avalonia.Editor;

namespace HyperText.TestApp.Editor;

// Has fields for the URI and the text of a link.
internal sealed class LinkForm : FlyoutForm
{
    private readonly HtmlEditor _editor;
    private readonly TextBox _uri;
    private readonly TextBox _text;
    private readonly Button _removeButton;

    // The text before the user has changed it
    private string _oldText = "";

    public LinkForm(HtmlEditor editor)
    {
        _editor = editor;
        _uri = AddField("Address, such as example.com", Confirm);
        _text = AddField("Text (optional)", Confirm);
        _removeButton = CreateButton("Remove link", () => Run(EditCommands.RemoveLink));
        AddRow(CreateButton("Set link", Confirm), _removeButton);
    }

    protected override void Update()
    {
        _uri.Text = _editor.State?.Text.Link ?? "";
        _oldText = (_editor.State?.Text.LinkText ?? _editor.SelectedText).ReplaceLineEndings(" ");
        _text.Text = _oldText;
        _removeButton.IsEnabled = _editor.CanExecute(EditCommands.RemoveLink);
        _uri.Focus();
    }

    private void Confirm()
    {
        if (_uri.Text is not { } uri || !EditCommands.IsLinkUri(uri))
        {
            _uri.Focus();
            return;
        }

        // The same text keeps its formats.
        var text = _text.Text == _oldText
            ? null
            : _text.Text;
        Run(EditCommands.SetLink(uri, text));
    }

    private void Run(EditCommand command)
    {
        Hide();
        _editor.Execute(command);
        _editor.Focus();
    }
}
