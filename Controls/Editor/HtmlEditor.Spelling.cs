using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using HyperText.Controls.Email;
using HyperText.Controls.Menus;
using HyperText.Editing.Commands;
using HyperText.Editing.Spelling;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;

namespace HyperText.Controls.Editor;

// Misspelled words
public partial class HtmlEditor
{
    private const int SuggestionCount = 5;

    // If the user does not press a key for this long, the word is probably complete.
    private static readonly TimeSpan TypingPause = TimeSpan.FromSeconds(1);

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
        AvaloniaProperty.Register<HtmlEditor, string?>(nameof(PersonalDictionaryPath), FindPersonalPath());

    // The dictionaries, or null if they are not loaded yet or if the user has turned this off
    private SpellChecker? _checker;

    // Counts the changes of the settings, because the dictionaries for the last one can arrive
    // before those of an earlier one.
    private int _checkerNumber;

    // The words for a certain state of the message and of the dictionaries
    private MisspellingFinder? _misspellingFinder;
    private List<Misspelling> _misspellings = [];
    private long _misspellingChangeCount = -1;
    private int _misspellingVersion;

    // Whether the user is typing the word with the caret. It would be annoying to see it marked
    // before it is complete.
    private bool _isTypingWord;
    private DispatcherTimer? _typingTimer;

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
    /// Finds the languages with a dictionary, for example for a menu of the host.
    /// </summary>
    /// <returns>The languages, such as <c>en-US</c>.</returns>
    public ImmutableArray<string> FindSpellingLanguages()
    {
        var languages = ImmutableArray.CreateBuilder<string>();
        foreach (var source in DictionarySource.FindAll(DictionaryFolders))
        {
            languages.Add(source.Language);
        }

        languages.Sort(StringComparer.OrdinalIgnoreCase);
        return languages.DrainToImmutable();
    }

    private static string FindPersonalPath()
    {
        const string FolderName = "HyperText";
        const string FileName = "PersonalDictionary.txt";
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), FolderName, FileName);
    }

    // Loads the dictionaries in the background. Until then, nothing is marked.
    private async Task PrepareSpelling()
    {
        // The message can be another one, and the words of the previous one do not exist in it.
        ForgetMisspellings();
        _checkerNumber++;
        var number = _checkerNumber;
        var languages = SpellingLanguages;
        var folders = DictionaryFolders;
        var path = PersonalDictionaryPath;
        var maximumWordCount = Limits.MaximumCachedWordCount;
        var checker = CheckSpelling && _editor is not null
            ? await Task.Run(() => SpellChecker.Create(languages, folders, path, maximumWordCount))
            : null;
        if (number == _checkerNumber)
        {
            _checker = checker;
            ForgetMisspellings();
            UpdateMarks();
        }
    }

    private void ForgetMisspellings()
    {
        _misspellingFinder = null;
        _misspellings = [];
        _misspellingChangeCount = -1;
    }

    // The words in the current state of the message
    private List<Misspelling> FindMisspellings()
    {
        if (_checker is not { } checker || _editor is not { } editor)
        {
            return [];
        }

        var changeCount = editor.Document.ChangeCount;
        if (changeCount != _misspellingChangeCount || checker.Version != _misspellingVersion)
        {
            _misspellingFinder ??= new MisspellingFinder(editor.Session, checker);
            _misspellings = _misspellingFinder.FindAll();
            _misspellingChangeCount = changeCount;
            _misspellingVersion = checker.Version;
        }

        return _misspellings;
    }

    private void AddMisspellings(RenderedPage page, PageMarks marks)
    {
        var caret = Document?.Selection.Focus;
        foreach (var misspelling in FindMisspellings())
        {
            if (_isTypingWord && caret is { } position && misspelling.Touches(position))
            {
                continue;
            }

            PageSelection.Create(page.Text, misspelling.Start, misspelling.End)?.AddTo(marks, MarkKind.Misspelling);
        }
    }

    // The word that the user types gets its mark when the caret leaves it, or after some time.
    private void ReportTyping()
    {
        _isTypingWord = true;
        if (_typingTimer is null)
        {
            _typingTimer = new DispatcherTimer { Interval = TypingPause };
            _typingTimer.Tick += (_, _) => EndTyping();
        }

        _typingTimer.Stop();
        _typingTimer.Start();
    }

    private void EndTyping()
    {
        _typingTimer?.Stop();
        if (_isTypingWord)
        {
            _isTypingWord = false;
            UpdateMarks();
        }
    }

    // Adds better words for the one with the caret. The result is this word, or null if it is
    // right.
    private async Task<string?> AddSpellingEntries(MenuBuilder menu)
    {
        if (_editor is not { Session: { HasSelection: true } session } editor || _checker is not { } checker)
        {
            return null;
        }

        var place = session.Start;
        if (FindMisspellings().Find(misspelling => misspelling.Touches(place)) is not { } misspelling)
        {
            return null;
        }

        var word = misspelling.Word;
        var suggestions = await Task.Run(() => checker.Suggest(word, SuggestionCount, CancellationToken.None));
        foreach (var suggestion in suggestions)
        {
            menu.AddSuggestion(suggestion, () => Replace(editor, misspelling, suggestion));
        }

        if (suggestions.Count == 0)
        {
            menu.Add(MenuLabels.NoSuggestions, static () => { }, false);
        }

        menu.StartGroup();
        menu.Add(MenuLabels.IgnoreWord, () =>
        {
            checker.Ignore(word);
            UpdateMarks();
        });
        menu.Add(MenuLabels.AddToDictionary, () => _ = AddToDictionary(checker, word), PersonalDictionaryPath is not null);
        return word;
    }

    // The new word gets the look of the old one, and the user can reverse this.
    private void Replace(DocumentEditor editor, Misspelling misspelling, string word)
    {
        if (_editor != editor || editor.Document.ChangeCount != _misspellingChangeCount)
        {
            return;
        }

        editor.Session.Select(misspelling.Start, misspelling.End);
        Execute(EditCommands.InsertText(word));
    }

    private async Task AddToDictionary(SpellChecker checker, string word)
    {
        await Task.Run(() => checker.AddToDictionary(word));
        UpdateMarks();
    }
}
