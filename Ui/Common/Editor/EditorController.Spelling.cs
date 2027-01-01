using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Editing.Commands;
using HyperText.Editing.Spelling;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Menus;

namespace HyperText.Ui.Common.Editor;

// Misspelled words
internal partial class EditorController
{
    // The file with the words of the user, in the folder for application data
    public static readonly string DefaultPersonalPath = FindPersonalPath();

    private const int SuggestionCount = 5;

    // If the user does not press a key for this long, the word is probably complete.
    private static readonly TimeSpan TypingPause = TimeSpan.FromSeconds(1);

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
    private ControllerTimer? _typingTimer;

    public bool CheckSpelling
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = true;

    public ImmutableArray<string> SpellingLanguages
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = [];

    public ImmutableArray<string> DictionaryFolders
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = [];

    public string? PersonalDictionaryPath
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = DefaultPersonalPath;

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

    // Changes a setting that needs other dictionaries.
    private void ChangeSpelling<TValue>(ref TValue setting, TValue value)
    {
        if (!EqualityComparer<TValue>.Default.Equals(setting, value))
        {
            setting = value;
            _ = PrepareSpelling();
        }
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
            _typingTimer = Host.CreateTimer(TypingPause);
            _typingTimer.Tick += EndTyping;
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
