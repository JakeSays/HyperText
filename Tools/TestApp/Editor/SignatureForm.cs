using System.Net;
using Avalonia.Controls;
using HyperText.Ui.Avalonia.Email;

namespace HyperText.TestApp.Editor;

// Has a field for the signature. A real mail program has a signature for each sender, and adds it
// to every new message.
internal sealed class SignatureForm : FlyoutForm
{
    private const double FieldHeight = 90;

    private readonly EmailEditor _editor;
    private readonly TextBox _text = new() { AcceptsReturn = true, Height = FieldHeight, PlaceholderText = "Signature" };

    public SignatureForm(EmailEditor editor)
    {
        _editor = editor;
        Add(_text);
        AddRow(CreateButton("Set signature", () => Set(CreateMarkup(_text.Text ?? ""))), CreateButton("Remove signature", () => Set("")));
    }

    protected override void Update()
    {
        _text.Focus();
    }

    private static string CreateMarkup(string text)
    {
        return WebUtility.HtmlEncode(text).ReplaceLineEndings("<br>");
    }

    private void Set(string markup)
    {
        Hide();
        _ = _editor.SetSignature(markup);
        _editor.Focus();
    }
}
