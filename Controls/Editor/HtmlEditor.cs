using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using HyperText.Controls.Email;
using HyperText.Controls.Html;
using HyperText.Controls.Viewer;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.History;
using HyperText.Editing.State;
using HyperText.Painting.Loading;

namespace HyperText.Controls.Editor;

/// <summary>
/// Lets the user write an HTML document. The control displays it like <see cref="HtmlViewer" />, so
/// the control usually is inside of a <see cref="ScrollViewer" />, too.
/// </summary>
/// <remarks>
/// The toolbar belongs to the host. It runs commands with <see cref="Execute" />, and displays the
/// <see cref="State" />. For email messages, use <see cref="EmailEditor" />.
/// </remarks>
public partial class HtmlEditor : HtmlControl
{
    // A document that does not contain anything. The doctype makes all programs use the current
    // rules.
    private const string EmptyDocument = "<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head><body></body></html>";

    /// <summary>Defines the property <see cref="UseCiteQuotes" />.</summary>
    public static readonly StyledProperty<bool> UseCiteQuotesProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(UseCiteQuotes));

    /// <summary>Defines the property <see cref="DefaultTextFormat" />.</summary>
    public static readonly StyledProperty<TextFormat?> DefaultTextFormatProperty =
        AvaloniaProperty.Register<HtmlEditor, TextFormat?>(nameof(DefaultTextFormat));

    /// <summary>Defines the property <see cref="State" />.</summary>
    public static readonly DirectProperty<HtmlEditor, EditorState?> StateProperty =
        AvaloniaProperty.RegisterDirect<HtmlEditor, EditorState?>(nameof(State), editor => editor.State);

    private readonly EditOptions _options = new();
    private DocumentEditor? _editor;
    private EditorState? _state;

    /// <summary>
    /// Whether <see cref="EditCommands.ToggleQuote" /> creates quotes as in email:
    /// <c>blockquote</c> elements with the attribute <c>type="cite"</c> and a line on the left. The
    /// default is false, which means plain <c>blockquote</c> elements. In an
    /// <see cref="EmailEditor" />, it is true. Quotes that already exist do not change.
    /// </summary>
    public bool UseCiteQuotes
    {
        get => GetValue(UseCiteQuotesProperty);
        set => SetValue(UseCiteQuotesProperty, value);
    }

    /// <summary>
    /// The font of new text, or null if the program of the reader decides about it. This is the
    /// default.
    /// </summary>
    public TextFormat? DefaultTextFormat
    {
        get => GetValue(DefaultTextFormatProperty);
        set => SetValue(DefaultTextFormatProperty, value);
    }

    /// <summary>
    /// The formats at the caret and the state of the history, or null while the control does not
    /// have a message.
    /// </summary>
    public EditorState? State
    {
        get => _state;
        private set => SetAndRaise(StateProperty, ref _state, value);
    }

    // The user writes a light document, which only looks dark on this screen. A quote in it can
    // have rules for dark colors, but the surrounding text does not follow them.
    private protected override bool SupportsDarkDesigns => false;

    // The object that changes the current document, or null while the control does not have a
    // document
    private protected DocumentEditor? DocumentEditor => _editor;

    private protected EditOptions Options => _options;

    /// <summary>
    /// The formats at the caret, the history or the document itself changed. This happens once for
    /// each action.
    /// </summary>
    public event EventHandler? StateChanged;

    static HtmlEditor()
    {
        AcceptInputMethods();
        AcceptDrops();
    }

    /// <summary>Starts an empty document.</summary>
    /// <returns>The end of the preparation.</returns>
    public Task StartDocument()
    {
        return LoadDocument(static _ => Task.FromResult(new DocumentSource(EmptyDocument)), null);
    }

    /// <summary>
    /// Loads a document, so that the user can change it. The work happens in the background, and
    /// the previous document stays until the new one is ready.
    /// </summary>
    /// <remarks>
    /// The control works with a copy that has the same look. A document from this control stays as
    /// it is. In any other one, style sheets become <c>style</c> attributes, and scripts, hidden
    /// elements and the content of the <c>head</c> element are missing.
    /// </remarks>
    /// <param name="markup">The HTML text.</param>
    /// <param name="uri">The URI of the document for relative links, or null.</param>
    /// <returns>Whether the control displays all of the document.</returns>
    public Task<LoadOutcome> Load(string markup, string? uri = null)
    {
        return LoadCopy(markup, uri, true, DocumentMarkup.Create);
    }

    /// <summary>Whether a command can run now.</summary>
    /// <param name="command">The command.</param>
    /// <returns>True if the command has something to do.</returns>
    public bool CanExecute(EditCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return _editor?.CanExecute(command) is true;
    }

    /// <summary>Runs a command.</summary>
    /// <param name="command">The command.</param>
    /// <returns>False if the command cannot run now.</returns>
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

    /// <summary>
    /// Creates the HTML text of the current document, for example to save it. The files of the
    /// pictures that the user has added are in the text as <c>data:</c> URIs, so the document does
    /// not need any other files for them. The document in the control stays as it is.
    /// </summary>
    /// <returns>
    /// The complete document, or an empty text while the control does not have one.
    /// </returns>
    public string GetHtml()
    {
        return _editor is { } editor && LoadedDocument is { } loadedDocument
            ? editor.CreateHtml(loadedDocument.GetEmbeddedImages())
            : "";
    }

    /// <summary>
    /// Marks the current state of the document as saved. The host calls this after it has saved the
    /// document.
    /// </summary>
    public void MarkSaved()
    {
        if (_editor is not null)
        {
            _editor.History.MarkSaved();
            ReportState();
        }
    }

    /// <summary>Applies the settings for commands.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == AllowFormattingProperty)
        {
            ChangeFormatting();
        }
        else if (change.Property == UseCiteQuotesProperty)
        {
            _options.UseCiteQuotes = UseCiteQuotes;
        }
        else if (change.Property == AutomaticFormatsProperty)
        {
            _options.AutomaticFormats = AutomaticFormats;
        }
        else if (change.Property == DefaultTextFormatProperty)
        {
            _options.DefaultFormats.Clear();
            DefaultTextFormat?.AddTo(_options.DefaultFormats);
        }
        else if (change.Property == CheckSpellingProperty
            || change.Property == SpellingLanguagesProperty
            || change.Property == DictionaryFoldersProperty
            || change.Property == PersonalDictionaryPathProperty)
        {
            _ = PrepareSpelling();
        }
    }

    /// <summary>Displays the caret.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        RestartBlinking();
    }

    /// <summary>Hides the caret.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _blinkingCaret.Stop();

        // If the user only changes to another application, the address may be incomplete.
        if (e.NewFocusedElement is not null)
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
