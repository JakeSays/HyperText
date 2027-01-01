using System;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.History;
using HyperText.Editing.State;
using HyperText.Painting.Loading;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Editor;

// The behavior of a control with which the user writes an HTML document
internal partial class EditorController : HtmlController
{
    // A document that does not contain anything. The doctype makes all programs use the current
    // rules.
    private const string EmptyDocument = "<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head><body></body></html>";

    private readonly EditOptions _options = new();
    private DocumentEditor? _editor;

    // Whether new quotes have a line on the left, as in email.
    public bool UseCiteQuotes
    {
        get => _options.UseCiteQuotes;
        set => _options.UseCiteQuotes = value;
    }

    public TextFormat? DefaultTextFormat
    {
        get;
        set
        {
            field = value;
            _options.DefaultFormats.Clear();
            value?.AddTo(_options.DefaultFormats);
        }
    }

    // The formats at the caret and the state of the history, or null while the control does not
    // have a message
    public EditorState? State { get; private set; }

    // The user writes a light document, which only looks dark on this screen. A quote in it can
    // have rules for dark colors, but the surrounding text does not follow them.
    private protected override bool SupportsDarkDesigns => false;

    // The object that changes the current document, or null while the control does not have a
    // document
    private protected DocumentEditor? DocumentEditor => _editor;

    private protected EditOptions Options => _options;

    // Happens once for each action.
    public event EventHandler? StateChanged;

    public EditorController(ControllerHost host)
        : base(host)
    {
        _options.UseCiteQuotes = false;
        _blinkingCaret = new BlinkingCaret(host, UpdateTopList);
        _dropScroller = new EdgeScroller(host);
        _dropScroller.Scrolled += UpdateDropPlace;
    }

    public Task StartDocument()
    {
        return LoadDocument(static _ => Task.FromResult(new DocumentSource(EmptyDocument)), null);
    }

    public Task<LoadOutcome> Load(string markup, string? uri = null)
    {
        return LoadCopy(markup, uri, true, DocumentMarkup.Create);
    }

    public bool CanExecute(EditCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return _editor?.CanExecute(command) is true;
    }

    public bool Execute(EditCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var isDone = Run(editor => editor.Execute(command));
        if (command is HistoryCommand)
        {
            // The user can have undone an automatic change, which must not happen again.
            _hasNewText = false;
        }

        return isDone;
    }

    public string GetHtml()
    {
        return _editor is { } editor && LoadedDocument is { } loadedDocument
            ? editor.CreateHtml(loadedDocument.GetEmbeddedImages())
            : "";
    }

    public void MarkSaved()
    {
        if (_editor is not null)
        {
            _editor.History.MarkSaved();
            ReportState();
        }
    }

    // Displays the caret.
    public override void ReceiveFocus(FocusReason reason)
    {
        base.ReceiveFocus(reason);
        RestartBlinking();
    }

    // Hides the caret.
    public override void LoseFocus(FocusDestination destination)
    {
        base.LoseFocus(destination);
        _blinkingCaret.Stop();

        // If the user only changes to another application, the address may be incomplete.
        if (destination is not FocusDestination.OtherApplication)
        {
            CompleteNewText();
        }
    }

    private protected override void OnDocumentChanged()
    {
        _editor?.Dispose();
        _editor = null;
        RememberCaret(null);
        if (LoadedDocument is { Document: { } document } loadedDocument && (Node?)document.Body is HtmlElement body)
        {
            _options.MaximumQuoteLevel = Limits.MaximumQuoteLevel;
            _options.MaximumTreeDepth = Limits.Parser.MaximumTreeDepth;
            _editor = new DocumentEditor(loadedDocument.Styles, body, _options, new EditHistory(document, Limits.MaximumHistorySize));
            var session = _editor.Session;

            // If the message begins with a table, the caret has to be in a cell. A selection of
            // cells could not start in front of the table.
            session.SetCaret(session.Paragraphs.FindFirst()?.FindPosition(0) ?? new DomPosition(body, 0));
            ApplyFormatting();
        }

        _ = PrepareSpelling();
    }

    private protected override void OnPageChanged()
    {
        UpdateCaret();
        if (_showsCaretAfterLayout)
        {
            _showsCaretAfterLayout = false;
            ShowCaret();
        }
    }

    private protected override void ReportSelection()
    {
        _editor?.EndTyping();
        _isTypingWord = false;
        _hasNewText = false;
        base.ReportSelection();
        RestartBlinking();
        ReportState();
    }

    // Runs something that can change the document. The page follows with the next layout.
    private protected bool Run(Func<DocumentEditor, bool> action)
    {
        if (_editor is not { Document: { } document } editor)
        {
            return false;
        }

        var changeCount = document.ChangeCount;
        var isDone = action(editor);
        RememberCaret(null);
        var isChanged = document.ChangeCount != changeCount;
        if (isChanged)
        {
            _hasNewText = true;
            _showsCaretAfterLayout = true;
            UpdatePage();
        }

        base.ReportSelection();
        RestartBlinking();
        ReportState();
        if (isChanged && !editor.HasComposition)
        {
            ContentChanged?.Invoke(this, EventArgs.Empty);
        }

        return isDone;
    }

    private void ReportState()
    {
        State = _editor is null
            ? null
            : new EditorState(_editor);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
