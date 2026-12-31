using System;
using Avalonia;
using Avalonia.Threading;
using HyperText.Editing.Commands;
using HyperText.Editing.Typing;

namespace HyperText.Controls.Editor;

// What happens while the user types: automatic changes, and suggestions by the host.
public partial class HtmlEditor
{
    /// <summary>Defines the property <see cref="AutomaticFormats" />.</summary>
    public static readonly StyledProperty<AutomaticFormats> AutomaticFormatsProperty =
        AvaloniaProperty.Register<HtmlEditor, AutomaticFormats>(nameof(AutomaticFormats), AutomaticFormats.All);

    /// <summary>Defines the property <see cref="AcceptsTab" />.</summary>
    public static readonly StyledProperty<bool> AcceptsTabProperty =
        AvaloniaProperty.Register<HtmlEditor, bool>(nameof(AcceptsTab), true);

    // Whether the last action has added or removed text, so an address before the caret can be a
    // new one.
    private bool _hasNewText;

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
    /// The place of the caret in the control, for example for a popup with suggestions. It is null
    /// if something is selected, or if the message does not have a place for a caret. After a
    /// change, the caret only gets its new place with the next layout.
    /// </summary>
    public Rect? CaretBounds => _blinkingCaret.List is not null && Document?.Selection.IsCollapsed is true
        ? LastCaretBounds
        : null;

    /// <summary>
    /// Whether the message does not contain any text, picture, table or line. A signature counts as
    /// text.
    /// </summary>
    public bool IsEmpty => _editor?.IsEmpty is not false;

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

    /// <summary>Finds the text of the paragraph that is before the caret.</summary>
    /// <param name="maximumLength">
    /// The largest number of characters. The last ones before the caret count.
    /// </param>
    /// <returns>The characters, or an empty text if something is selected.</returns>
    public string GetTextBeforeCaret(int maximumLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumLength);
        var text = _editor?.GetTextBeforeCaret() ?? "";
        return text[^Math.Min(maximumLength, text.Length)..];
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
        return Run(static editor => editor.CompleteLink());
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
        return _editor?.CreatePlainText(true) ?? "";
    }

    // The caret has its new place after the layout, which comes before the next key.
    private void ReportTypedText(string text)
    {
        if (TextTyped is not null)
        {
            Dispatcher.UIThread.Post(() => TextTyped?.Invoke(this, new TextTypedEventArgs(text)), DispatcherPriority.Loaded);
        }
    }

    // An address that the user has just typed is complete when the user leaves the message.
    private void CompleteNewText()
    {
        if (_hasNewText)
        {
            CompleteLink();
        }
    }
}
