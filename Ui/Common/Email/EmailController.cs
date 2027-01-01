using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HyperText.Editing.Email;
using HyperText.Editing.Formats;
using HyperText.Painting.Loading;
using HyperText.Ui.Common.Editor;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Email;

// The behavior of a control with which the user writes an email message: a new one, a reply, or one
// that forwards another message
internal sealed class EmailController : EditorController
{
    // The signature of the current message
    private SignatureEditor? _signatureEditor;

    // What happens to the CSS of the original in the next reply, forwarded message or draft
    public QuotedCss QuotedCss { get; set; }

    // What the Enter key does inside a quoted message
    public EnterInQuote EnterInQuote
    {
        get;
        set
        {
            field = value;
            ChangeEnterKey();
        }
    }

    private protected override bool KeepsOriginalCss => QuotedCss is QuotedCss.KeepOriginal;

    public EmailController(ControllerHost host)
        : base(host)
    {
        Options.CheckQuotes = false;
        UseCiteQuotes = true;

        // The sender of a quoted message could confuse the user with it.
        UseCustomCursors = false;
        ChangeEnterKey();
    }

    public Task<LoadOutcome> StartReply(string original, string introduction, string? uri = null)
    {
        return StartWithOriginal(original, introduction, uri, false);
    }

    public Task<LoadOutcome> StartForward(string original, string introduction, string? uri = null)
    {
        return StartWithOriginal(original, introduction, uri, true);
    }

    public async Task<bool> SetSignature(string markup, bool keepsChanges = false)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (_signatureEditor is not { } editor || LoadedDocument is not { } loadedDocument)
        {
            return false;
        }

        var source = await Clean(markup, loadedDocument, null);
        if (_signatureEditor != editor)
        {
            return false;
        }

        await Task.Run(() => source.Images.ForEach(image => loadedDocument.AddImage(image)));
        return _signatureEditor == editor && Run(_ => editor.SetSignature(source.Markup, keepsChanges));
    }

    public string GetPlainText(bool includesQuotes)
    {
        return DocumentEditor?.CreatePlainText(includesQuotes) ?? "";
    }

    public OutgoingMessage? CreateMessage()
    {
        return DocumentEditor is { } editor && LoadedDocument is { } loadedDocument
            ? OutgoingMessage.Create(editor, loadedDocument.GetEmbeddedImages(), FindHiddenNodes(loadedDocument))
            : null;
    }

    private protected override void OnDocumentChanged()
    {
        base.OnDocumentChanged();
        _signatureEditor = DocumentEditor is null
            ? null
            : new SignatureEditor(DocumentEditor);
    }

    private void ChangeEnterKey()
    {
        Options.SplitQuotes = EnterInQuote is EnterInQuote.SplitQuote;
    }

    private Task<LoadOutcome> StartWithOriginal(string original, string introduction, string? uri, bool isForward)
    {
        ArgumentNullException.ThrowIfNull(introduction);

        // The host can change its settings while the work in the background goes on.
        var defaultFormats = new Dictionary<InheritedFormat, string>(Options.DefaultFormats);
        return LoadCopy(original, uri, false, content => ReplyMarkup.Create(content, introduction, isForward, defaultFormats));
    }
}
