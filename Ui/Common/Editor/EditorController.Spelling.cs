using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Editing.Commands;
using HyperText.Editing.Spelling;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Menus;

namespace HyperText.Ui.Common.Editor;

// Misspelled words
public partial class EditorController
{
    // The file with the words of the user, in the folder for application data
    internal static readonly string DefaultPersonalPath = FindPersonalPath();

    private const int SuggestionCount = 5;

    // The visible part of the page, and as much above and below it
    private const int MarginCount = 3;

    // If the user does not press a key for this long, the word is probably complete.
    private static readonly TimeSpan TypingPause = TimeSpan.FromSeconds(1);

    // The dictionaries, or null if they are not loaded yet or if the user has turned this off
    private SpellChecker? _checker;
    private AcceptedWordWatcher? _wordWatcher;

    // Counts the changes of the settings, because the dictionaries for the last one can arrive
    // before those of an earlier one.
    private int _checkerNumber;

    // The words for a certain state of the message and of the dictionaries, in a part of the page
    private MisspellingFinder? _misspellingFinder;
    private List<Misspelling> _misspellings = [];
    private PhysicalRect? _checkedArea;
    private RenderedPage? _checkedPage;
    private long _misspellingChangeCount = -1;
    private int _misspellingVersion;

    // Whether the user is typing the word with the caret. It would be annoying to see it marked
    // before it is complete.
    private bool _isTypingWord;
    private ControllerTimer? _typingTimer;

    internal bool CheckSpelling
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = true;

    internal ImmutableArray<string> SpellingLanguages
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = [];

    internal ImmutableArray<string> DictionaryFolders
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = [];

    internal string? PersonalDictionaryPath
    {
        get;
        set => ChangeSpelling(ref field, value);
    } = DefaultPersonalPath;

    /// <summary>
    /// The spelling checker of the application. Editors with the same object also share the ignored
    /// words, and their settings for languages and dictionaries do not have an effect. The default
    /// is null, which means that the control creates an object from its settings.
    /// </summary>
    public SpellChecker? SpellChecker
    {
        get;
        set => ChangeSpelling(ref field, value);
    }

    internal ImmutableArray<string> FindSpellingLanguages()
    {
        var languages = ImmutableArray.CreateBuilder<string>();
        foreach (var source in DictionarySource.FindAll(DictionaryFolders))
        {
            languages.Add(source.Language);
        }

        languages.Sort(StringComparer.OrdinalIgnoreCase);
        return languages.DrainToImmutable();
    }

    // Updates the marks after the user has added or ignored a word, perhaps in another editor.
    // Every thread can call this.
    internal void RequestMarks()
    {
        Host.Post(UpdateMarks);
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
            ? SpellChecker ?? await Task.Run(() => SpellChecker.Create(languages, folders, path, maximumWordCount))
            : null;
        if (number == _checkerNumber)
        {
            _wordWatcher?.Stop();
            _wordWatcher = checker is null
                ? null
                : new AcceptedWordWatcher(this, checker);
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
        _checkedArea = null;
        _checkedPage = null;
    }

    // The user has scrolled, so other words can need marks.
    private protected override void OnVisibleAreaChanged(PhysicalRect area)
    {
        var isOutside = _checkedArea is not { } checkedArea || area.Top < checkedArea.Top || area.Bottom > checkedArea.Bottom;
        if (_checker is not null && CurrentPage is not null && isOutside)
        {
            UpdateMarks();
        }
    }

    // The words in the visible part of the page and in a margin around it, so that not every step
    // of the mouse wheel needs new marks
    private List<Misspelling> FindMisspellings(RenderedPage page)
    {
        if (_checker is not { } checker || _editor is not { } editor || FindVisiblePageArea() is not { } area)
        {
            return [];
        }

        var changeCount = editor.Document.ChangeCount;
        var isCurrent = page == _checkedPage && changeCount == _misspellingChangeCount && checker.Version == _misspellingVersion;
        if (!isCurrent || _checkedArea is not { } checkedArea || area.Top < checkedArea.Top || area.Bottom > checkedArea.Bottom)
        {
            var size = new PhysicalSize(area.Size.Width, area.Size.Height * MarginCount);
            var enlargedArea = new PhysicalRect(new PhysicalOffset(area.Left, area.Top - area.Size.Height), size);
            _misspellingFinder ??= new MisspellingFinder(editor.Session, checker);
            _misspellings = _misspellingFinder.Find(VisibleTextFinder.Find(page.Root, enlargedArea));
            _misspellingChangeCount = changeCount;
            _misspellingVersion = checker.Version;
            _checkedArea = enlargedArea;
            _checkedPage = page;
        }

        return _misspellings;
    }

    private void AddMisspellings(RenderedPage page, PageMarks marks)
    {
        var caret = Document?.Selection.Focus;
        foreach (var misspelling in FindMisspellings(page))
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

    /// <summary>
    /// Adds the entries for a misspelled word: the words that the user probably meant, and the
    /// entries for ignoring the word and for adding it to the dictionary.
    /// </summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The word with the caret, or null if it is correct.</returns>
    protected async Task<string?> AddSpellingEntries(MenuBuilder menu)
    {
        if (_editor is not { Session: { HasSelection: true } session } editor || _checker is not { } checker || CurrentPage is not { } page)
        {
            return null;
        }

        var place = session.Start;
        if (FindMisspellings(page).Find(misspelling => misspelling.Touches(place)) is not { } misspelling)
        {
            return null;
        }

        var word = misspelling.Word;
        var suggestions = await Task.Run(() => checker.FindSuggestions(word, SuggestionCount, CancellationToken.None));
        foreach (var suggestion in suggestions)
        {
            menu.AddSuggestion(suggestion, () => Replace(editor, misspelling, suggestion));
        }

        if (suggestions.Count == 0)
        {
            menu.Add(MenuLabels.NoSuggestions, static () => { }, false);
        }

        menu.StartGroup();
        menu.Add(MenuLabels.IgnoreWord, () => checker.Ignore(word));
        menu.Add(MenuLabels.AddToDictionary, () => _ = Task.Run(() => checker.AddToDictionary(word)), checker.HasPersonalDictionary);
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
}
