using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.State;
using HyperText.Painting.Loading;
using HyperText.Ui.Avalonia.Email;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Avalonia.Html;
using HyperText.Ui.Avalonia.Viewer;
using HyperText.Ui.Common.Editor;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Avalonia.Editor;

/// <summary>
/// Lets the user write an HTML document. The control displays it like <see cref="HtmlViewer" />, so
/// the control usually is inside a <see cref="ScrollViewer" />, too.
/// </summary>
/// <remarks>
/// The toolbar belongs to the host. It runs commands with <see cref="Execute" />, and displays the
/// <see cref="State" />. For email messages, use <see cref="EmailEditor" />.
/// </remarks>
public partial class HtmlEditor : HtmlControl
{
    /// <summary>Defines the property <see cref="AllowFormatting" />.</summary>
    public static readonly StyledProperty<bool> AllowFormattingProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(AllowFormatting), true);

    /// <summary>Defines the property <see cref="UseCiteQuotes" />.</summary>
    public static readonly StyledProperty<bool> UseCiteQuotesProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(UseCiteQuotes));

    /// <summary>Defines the property <see cref="DefaultTextFormat" />.</summary>
    public static readonly StyledProperty<TextFormat?> DefaultTextFormatProperty =
        AvaloniaProperty.Register<HtmlEditor, TextFormat?>(nameof(DefaultTextFormat));

    /// <summary>Defines the property <see cref="State" />.</summary>
    public static readonly DirectProperty<HtmlEditor, EditorState?> StateProperty =
        AvaloniaProperty.RegisterDirect<HtmlEditor, EditorState?>(nameof(State), static editor => editor.State);

    private static readonly SettingMap<HtmlEditor> Settings = new();

    private EditorState? _state;

    /// <summary>
    /// Whether the document can contain more than plain text. The default is true. If this is
    /// false, the document only consists of lines and quotes, and commands for anything else cannot
    /// run. Setting this to false also converts the current document, and the user can undo this.
    /// <see cref="GetPlainText" /> then returns everything that the user sees.
    /// </summary>
    public bool AllowFormatting
    {
        get => GetValue(AllowFormattingProperty);
        set => SetValue(AllowFormattingProperty, value);
    }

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

    internal new EditorController Controller => (EditorController)base.Controller;

    /// <summary>
    /// The formats at the caret, the history or the document itself changed. This happens once for
    /// each action.
    /// </summary>
    public event EventHandler? StateChanged;

    static HtmlEditor()
    {
        Settings.Add(AllowFormattingProperty, static editor => editor.Controller.AllowFormatting = editor.AllowFormatting);
        Settings.Add(UseCiteQuotesProperty, static editor => editor.Controller.UseCiteQuotes = editor.UseCiteQuotes);
        Settings.Add(DefaultTextFormatProperty, static editor => editor.Controller.DefaultTextFormat = editor.DefaultTextFormat);
        Settings.Add(PasteModeProperty, static editor => editor.Controller.PasteMode = editor.PasteMode);
        Settings.Add(AutomaticFormatsProperty, static editor => editor.Controller.AutomaticFormats = editor.AutomaticFormats);
        Settings.Add(AcceptsTabProperty, static editor => editor.Controller.AcceptsTab = editor.AcceptsTab);
        Settings.Add(CheckSpellingProperty, static editor => editor.Controller.CheckSpelling = editor.CheckSpelling);
        Settings.Add(SpellingLanguagesProperty, static editor => editor.Controller.SpellingLanguages = editor.SpellingLanguages);
        Settings.Add(DictionaryFoldersProperty, static editor => editor.Controller.DictionaryFolders = editor.DictionaryFolders);
        Settings.Add(PersonalDictionaryPathProperty, static editor => editor.Controller.PersonalDictionaryPath = editor.PersonalDictionaryPath);
    }

    /// <summary>
    /// Creates an empty editor. The next call is <see cref="StartDocument" /> or
    /// <see cref="Load" />.
    /// </summary>
    public HtmlEditor()
        : this(static host => new EditorController(host))
    {
    }

    private protected HtmlEditor(Func<ControllerHost, EditorController> createController)
        : base(createController)
    {
        Settings.CopyAll(this);
        Controller.StateChanged += (_, e) =>
        {
            State = Controller.State;
            StateChanged?.Invoke(this, e);
        };
        FollowContent();
    }

    /// <summary>Starts an empty document.</summary>
    /// <returns>The end of the preparation.</returns>
    public Task StartDocument()
    {
        return Controller.StartDocument();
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
        return Controller.Load(markup, uri);
    }

    /// <summary>Whether a command can run now.</summary>
    /// <param name="command">The command.</param>
    /// <returns>True if the command has something to do.</returns>
    public bool CanExecute(EditCommand command)
    {
        return Controller.CanExecute(command);
    }

    /// <summary>Runs a command.</summary>
    /// <param name="command">The command.</param>
    /// <returns>False if the command cannot run now.</returns>
    public bool Execute(EditCommand command)
    {
        return Controller.Execute(command);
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
        return Controller.GetHtml();
    }

    /// <summary>
    /// Marks the current state of the document as saved. The host calls this after it has saved the
    /// document.
    /// </summary>
    public void MarkSaved()
    {
        Controller.MarkSaved();
    }

    /// <summary>
    /// Exchanges the current match of the last search, and goes on to the next one. The new text
    /// looks like the start of the old one.
    /// </summary>
    /// <param name="text">
    /// The new text. An empty one deletes the match. Line breaks become spaces.
    /// </param>
    /// <returns>False if the search does not have a match.</returns>
    public bool ReplaceMatch(string text)
    {
        return Controller.ReplaceMatch(text);
    }

    /// <summary>
    /// Exchanges all matches of the last search in one step. The selection stays.
    /// </summary>
    /// <param name="text">
    /// The new text. An empty one deletes the matches. Line breaks become spaces.
    /// </param>
    /// <returns>The number of the exchanged matches.</returns>
    public int ReplaceAllMatches(string text)
    {
        return Controller.ReplaceAllMatches(text);
    }

    /// <summary>Applies the settings of the control.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        Settings.Copy(this, change.Property);
    }
}
