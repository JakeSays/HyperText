using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Editing.Typing;
using HyperText.Ui.Avalonia.Email;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Avalonia.Transfer;
using HyperText.Ui.Common.Editor;
using HyperText.Ui.Common.Html;

namespace HyperText.Ui.Avalonia.Editor;

// Content from the clipboard and from the host, and what happens while the user types
public partial class HtmlEditor
{
    /// <summary>Defines the property <see cref="PasteMode" />.</summary>
    public static readonly StyledProperty<PasteMode> PasteModeProperty =
        AvaloniaProperty.Register<HtmlEditor, PasteMode>(nameof(PasteMode));

    /// <summary>Defines the property <see cref="AutomaticFormats" />.</summary>
    public static readonly StyledProperty<AutomaticFormats> AutomaticFormatsProperty =
        AvaloniaProperty.Register<HtmlEditor, AutomaticFormats>(nameof(AutomaticFormats), AutomaticFormats.All);

    /// <summary>Defines the property <see cref="AcceptsTab" />.</summary>
    public static readonly StyledProperty<bool> AcceptsTabProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(AcceptsTab), true);

    /// <summary>Defines the property <see cref="CheckSpelling" />.</summary>
    public static readonly StyledProperty<bool> CheckSpellingProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(CheckSpelling), true);

    /// <summary>Defines the property <see cref="SpellingLanguages" />.</summary>
    public static readonly StyledProperty<ImmutableArray<string>> SpellingLanguagesProperty =
        AvaloniaProperty.Register<HtmlEditor, ImmutableArray<string>>(nameof(SpellingLanguages), []);

    /// <summary>Defines the property <see cref="DictionaryFolders" />.</summary>
    public static readonly StyledProperty<ImmutableArray<string>> DictionaryFoldersProperty =
        AvaloniaProperty.Register<HtmlEditor, ImmutableArray<string>>(nameof(DictionaryFolders), []);

    /// <summary>Defines the property <see cref="PersonalDictionaryPath" />.</summary>
    public static readonly StyledProperty<string?> PersonalDictionaryPathProperty =
        AvaloniaProperty.Register<HtmlEditor, string?>(nameof(PersonalDictionaryPath), EditorController.DefaultPersonalPath);

    /// <summary>
    /// What pasted content keeps of its look. The default is
    /// <see cref="Editing.Cleaning.PasteMode.KeepFormatting" />.
    /// </summary>
    public PasteMode PasteMode
    {
        get => GetValue(PasteModeProperty);
        set => SetValue(PasteModeProperty, value);
    }

    /// <summary>
    /// What the control changes on its own while the user types, for example an address to a link.
    /// The default is <see cref="Editing.Typing.AutomaticFormats.All" />.
    /// </summary>
    public AutomaticFormats AutomaticFormats
    {
        get => GetValue(AutomaticFormatsProperty);
        set => SetValue(AutomaticFormatsProperty, value);
    }

    /// <summary>
    /// Whether the Tab key has a function in lists and tables: it changes the level of an item, and
    /// selects the next cell. This is the default. Otherwise, and everywhere else, the key moves
    /// the focus to the next control.
    /// </summary>
    public bool AcceptsTab
    {
        get => GetValue(AcceptsTabProperty);
        set => SetValue(AcceptsTabProperty, value);
    }

    /// <summary>
    /// Whether the control marks misspelled words. This is the default. Preformatted text is not
    /// checked, and neither are quotes and the signature in an <see cref="EmailEditor" />.
    /// </summary>
    public bool CheckSpelling
    {
        get => GetValue(CheckSpellingProperty);
        set => SetValue(CheckSpellingProperty, value);
    }

    /// <summary>
    /// The languages of the user, for example <c>en-US</c>. A word is correct if any of them
    /// contains it. If the list is empty, the language of the system applies. If all of the
    /// languages lack a dictionary, the control does not mark anything.
    /// </summary>
    public ImmutableArray<string> SpellingLanguages
    {
        get => GetValue(SpellingLanguagesProperty);
        set => SetValue(SpellingLanguagesProperty, value);
    }

    /// <summary>
    /// The folders with dictionaries in the format of Hunspell, whose files end with <c>.aff</c>
    /// and <c>.dic</c>. The control itself only contains the one for US English. On Linux and
    /// macOS, it also finds those of the system.
    /// </summary>
    public ImmutableArray<string> DictionaryFolders
    {
        get => GetValue(DictionaryFoldersProperty);
        set => SetValue(DictionaryFoldersProperty, value);
    }

    /// <summary>
    /// The text file with the words that the user has added, or null to keep such words only until
    /// the message is closed. Usually, this is a file in the folder for application data.
    /// </summary>
    public string? PersonalDictionaryPath
    {
        get => GetValue(PersonalDictionaryPathProperty);
        set => SetValue(PersonalDictionaryPathProperty, value);
    }

    /// <summary>
    /// The place of the caret in the control, for example for a popup with suggestions. It is null
    /// if something is selected, or if the message does not have a place for a caret. After a
    /// change, the caret only gets its new place with the next layout.
    /// </summary>
    public Rect? CaretBounds => Controller.CaretBounds is { } bounds
        ? ToolkitConverter.Convert(bounds)
        : null;

    /// <summary>
    /// Whether the message does not contain any text, picture, table or line. A signature counts as
    /// text.
    /// </summary>
    public bool IsEmpty => Controller.IsEmpty;

    /// <summary>
    /// The user has typed something, and the control already displays it. A host can use this for
    /// suggestions, together with <see cref="GetTextBeforeCaret" />, <see cref="CaretBounds" /> and
    /// <see cref="EditCommands.ReplaceBeforeCaret" />.
    /// </summary>
    public event EventHandler<TextTypedEventArgs>? TextTyped;

    /// <summary>
    /// The content of the message changed, for example so that the host can save a draft after some
    /// time. The event does not happen when the host loads another message.
    /// </summary>
    public event EventHandler? ContentChanged;

    /// <summary>
    /// The user has dropped or pasted files that the control cannot insert: files that are not
    /// pictures, folders, and pictures with more bytes than
    /// <see cref="HtmlLimits.MaximumPasteSize" />. The host decides what to do with them. A mail
    /// program usually attaches them.
    /// </summary>
    public event EventHandler<FilesReceivedEventArgs>? FilesReceived;

    /// <summary>
    /// Moves the selected part of the message to the clipboard. If nothing is selected, neither the
    /// message nor the clipboard changes.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public Task Cut()
    {
        return Controller.Cut();
    }

    /// <summary>
    /// Replaces the selection by the content of the clipboard: formatted text, an image, or plain
    /// text. <see cref="PasteMode" /> decides about the look. Scripts, hidden text and the like
    /// never become a part of the message.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public Task Paste()
    {
        return Controller.Paste();
    }

    /// <summary>
    /// Replaces the selection by the content of the clipboard, for example for a menu with several
    /// ways to paste. <see cref="PasteMode" /> does not matter here.
    /// </summary>
    /// <param name="mode">What the content keeps of its look.</param>
    /// <returns>The end of the operation.</returns>
    public Task Paste(PasteMode mode)
    {
        return Controller.Paste(mode);
    }

    /// <summary>
    /// Replaces the selection by the text on the clipboard. The text gets the look of its new
    /// place. If the clipboard does not contain any text, nothing changes.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public Task PasteAsPlainText()
    {
        return Controller.PasteAsPlainText();
    }

    /// <summary>
    /// Replaces the selection by HTML from the host. Scripts, hidden text and the like are left
    /// out, as in pasted content. The work happens in the background, and the user can go on
    /// writing in the meantime.
    /// </summary>
    /// <param name="markup">The HTML text.</param>
    /// <param name="mode">What the content keeps of its look.</param>
    /// <returns>
    /// False if the text does not contain anything, or if the message was exchanged in the
    /// meantime.
    /// </returns>
    public Task<bool> InsertHtml(string markup, PasteMode mode = PasteMode.KeepFormatting)
    {
        return Controller.InsertHtml(markup, mode);
    }

    /// <summary>
    /// Replaces the selection by a picture, which becomes a part of the message. A picture that is
    /// too wide is displayed in a smaller size, but the file stays the same.
    /// </summary>
    /// <param name="file">The content of the file. It must not change after this.</param>
    /// <param name="fileName">
    /// The name for the readers of the message, which does not contain a folder, or null.
    /// </param>
    /// <param name="alternativeText">
    /// What the picture shows, for readers who cannot see it, or null.
    /// </param>
    /// <param name="maximumWidth">
    /// The largest width in pixels of the message, or null for the width of the place with the
    /// caret. This place is as wide as the window, and the readers of the message have other
    /// windows.
    /// </param>
    /// <returns>
    /// False if the file is not a picture that the control can display, if the message is a plain
    /// text, or if the message was exchanged in the meantime.
    /// </returns>
    public Task<bool> InsertImage(ReadOnlyMemory<byte> file, string? fileName = null, string? alternativeText = null, double? maximumWidth = null)
    {
        return Controller.InsertImage(file, fileName, alternativeText, maximumWidth);
    }

    /// <summary>
    /// Finds the languages with a dictionary, for example for a menu of the host.
    /// </summary>
    /// <returns>The languages, such as <c>en-US</c>.</returns>
    public ImmutableArray<string> FindSpellingLanguages()
    {
        return Controller.FindSpellingLanguages();
    }

    /// <summary>Finds the text of the paragraph that is before the caret.</summary>
    /// <param name="maximumLength">
    /// The largest number of characters. The last ones before the caret count.
    /// </param>
    /// <returns>The characters, or an empty text if something is selected.</returns>
    public string GetTextBeforeCaret(int maximumLength)
    {
        return Controller.GetTextBeforeCaret(maximumLength);
    }

    /// <summary>
    /// Turns the address of a web page or of a person directly before the caret into a link. The
    /// control does this on its own when the user goes on writing or leaves it, so a host only
    /// needs this before it uses the message while the control has the focus.
    /// </summary>
    /// <returns>
    /// False if the text before the caret is not an address, or if <see cref="AutomaticFormats" />
    /// does not include links.
    /// </returns>
    public bool CompleteLink()
    {
        return Controller.CompleteLink();
    }

    /// <summary>
    /// Converts the current document to plain text, for example to search for words in it.
    /// </summary>
    /// <returns>
    /// The text. Quoted lines start with <c>&gt;</c>, and the URI of a link is behind its text.
    /// Each line ends with a single line feed, and long lines are not wrapped.
    /// </returns>
    public string GetPlainText()
    {
        return Controller.GetPlainText();
    }

    private void FollowContent()
    {
        Controller.TextTyped += (_, e) => TextTyped?.Invoke(this, e);
        Controller.ContentChanged += (_, e) => ContentChanged?.Invoke(this, e);
        Controller.FilesReceived += files =>
        {
            var items = files.Select(static file => ((StorageFile)file).Item);
            FilesReceived?.Invoke(this, new FilesReceivedEventArgs([.. items]));
        };
    }
}
