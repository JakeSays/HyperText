using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Threading;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Spelling;

/// <summary>
/// Finds misspelled words in texts. If there are several languages, a word only has to be correct
/// in one of them.
/// </summary>
/// <remarks>
/// Only one thread at a time can use an instance, except for <see cref="FindSuggestions" /> and
/// <see cref="AddToDictionary" />, which another thread can call at the same time.
/// </remarks>
public sealed class SpellChecker
{
    // A long message has about 20,000 different words at most.
    internal const int DefaultMaximumWordCount = 100_000;

    private const char Apostrophe = '\'';
    private const char CurlyApostrophe = '’';
    private const string SoftHyphen = "\u00AD";

    private readonly ImmutableArray<SpellingDictionary> _dictionaries;
    private readonly PersonalDictionary? _personalWords;
    private readonly MistakeCosts _costs = new();
    private readonly HashSet<string> _ignoredWords = [];
    private readonly int _maximumWordCount;

    // The results so far, because most words are in a message several times. Beyond the limit, they
    // start again.
    private readonly Dictionary<string, bool> _results = [];

    // The state of the words of the user that the results belong to
    private int _personalWordCount;

    /// <summary>
    /// Whether <see cref="AddToDictionary" /> is possible, because there is a file for the words of
    /// the user.
    /// </summary>
    public bool HasPersonalDictionary => _personalWords is not null;

    /// <summary>
    /// A number that changes whenever words can have become correct. Code that keeps the results
    /// for a text can compare it.
    /// </summary>
    public int Version => _ignoredWords.Count + (_personalWords?.WordCount ?? 0);

    /// <summary>
    /// Happens when <see cref="Version" /> has changed: after <see cref="Ignore" />, and after any
    /// object with the same file has added a word. In the second case, the event comes from the
    /// thread that has added the word.
    /// </summary>
    public event EventHandler? VersionChanged;

    internal SpellChecker(
        ImmutableArray<SpellingDictionary> dictionaries,
        PersonalDictionary? personalWords,
        int maximumWordCount = DefaultMaximumWordCount)
    {
        _dictionaries = dictionaries;
        _personalWords = personalWords;
        _maximumWordCount = maximumWordCount;
        personalWords?.AddChecker(this);
    }

    /// <summary>
    /// Loads the dictionaries of some languages. This needs some time, so call it in the
    /// background.
    /// </summary>
    /// <param name="languages">
    /// The languages, for example "en-US". If the list is empty, the language of the system counts.
    /// </param>
    /// <param name="folders">
    /// The folders with the dictionaries of the application. They contain pairs of files with the
    /// extensions <c>.aff</c> and <c>.dic</c>. English is a part of the library.
    /// </param>
    /// <param name="personalPath">
    /// The file with the words of the user, or null. <see cref="AddToDictionary" /> creates it.
    /// </param>
    /// <param name="maximumWordCount">
    /// How many different words the object remembers. Beyond this number, it starts again.
    /// </param>
    /// <returns>
    /// The spelling checker, or null if none of the languages has a dictionary.
    /// </returns>
    public static SpellChecker? Create(
        ImmutableArray<string> languages,
        ImmutableArray<string> folders,
        string? personalPath,
        int maximumWordCount = DefaultMaximumWordCount)
    {
        var usedLanguages = languages.IsDefaultOrEmpty
            ? [CultureInfo.CurrentUICulture.Name]
            : languages;
        var usedFolders = folders.IsDefault
            ? []
            : folders;
        var dictionaries = ImmutableArray.CreateBuilder<SpellingDictionary>();
        foreach (var language in usedLanguages)
        {
            if (DictionarySource.Find(language, usedFolders) is { } source && DictionaryStore.Load(source) is { } dictionary && !dictionaries.Contains(dictionary))
            {
                dictionaries.Add(dictionary);
            }
        }

        if (dictionaries.Count == 0)
        {
            return null;
        }

        var personalWords = string.IsNullOrEmpty(personalPath)
            ? null
            : PersonalDictionary.Open(personalPath);
        return new SpellChecker(dictionaries.DrainToImmutable(), personalWords, maximumWordCount);
    }

    /// <summary>Finds all misspelled words in a text.</summary>
    /// <param name="text">The text, for example a paragraph.</param>
    /// <returns>The places of the words.</returns>
    public List<TextRange> FindErrors(string text)
    {
        var errors = new List<TextRange>();
        foreach (var range in WordScanner.FindWords(text))
        {
            if (!IsCorrect(text.AsSpan(range.Start, range.End - range.Start)))
            {
                AddWrongParts(text, range, errors);
            }
        }

        return errors;
    }

    /// <summary>Treats a word as correct from now on, but only in this object.</summary>
    /// <param name="word">The word.</param>
    public void Ignore(string word)
    {
        if (_ignoredWords.Add(word))
        {
            _results.Clear();
            ReportNewVersion();
        }
    }

    /// <summary>
    /// Adds a word to the file with the words of the user. All objects with the same file treat it
    /// as correct then. This only has an effect if the object has such a file.
    /// </summary>
    /// <param name="word">The word.</param>
    public void AddToDictionary(string word)
    {
        _personalWords?.Add(word);
    }

    /// <summary>
    /// Finds the words that the user probably meant. This needs some time, so call it in the
    /// background.
    /// </summary>
    /// <param name="word">The misspelled word.</param>
    /// <param name="maximumCount">The largest number of results.</param>
    /// <param name="cancellationToken">Stops the search.</param>
    /// <returns>The words. The most likely one is the first.</returns>
    public List<string> FindSuggestions(string word, int maximumCount, CancellationToken cancellationToken)
    {
        var suggestions = new List<Suggestion>();
        var script = SpellingDictionary.FindScript(word);
        var usualWord = Simplify(word).Replace(CurlyApostrophe, Apostrophe);
        foreach (var dictionary in _dictionaries)
        {
            if (script is not null && dictionary.Knows(script.Value))
            {
                var finder = new SuggestionFinder(dictionary, _costs);
                suggestions.AddRange(finder.Find(usualWord, maximumCount, cancellationToken));
            }
        }

        // The best words of all languages
        suggestions.Sort(static (first, second) => second.Score.CompareTo(first.Score));
        var words = new List<string>();
        foreach (var suggestion in suggestions)
        {
            if (words.Count < maximumCount && !words.Contains(suggestion.Word))
            {
                words.Add(suggestion.Word);
            }
        }

        return words;
    }

    internal void ReportNewVersion()
    {
        VersionChanged?.Invoke(this, EventArgs.Empty);
    }

    // A compound word such as "well-known" only needs correct parts.
    private void AddWrongParts(string text, TextRange word, List<TextRange> errors)
    {
        var start = word.Start;
        for (var i = word.Start; i <= word.End; i++)
        {
            var isEnd = i == word.End || text[i] is '-' or '\u2010';
            if (!isEnd)
            {
                continue;
            }

            // Letters and prefixes such as the one in "e-mail"
            if (i - start > 1 && !IsCorrect(text.AsSpan(start, i - start)))
            {
                errors.Add(new TextRange(start, i));
            }

            start = i + 1;
        }
    }

    // The caller does this for the whole message after every key press, so a known word must not
    // create any object.
    private bool IsCorrect(ReadOnlySpan<char> word)
    {
        var personalWordCount = _personalWords?.WordCount ?? 0;
        if (_results.Count >= _maximumWordCount || personalWordCount != _personalWordCount)
        {
            _results.Clear();
            _personalWordCount = personalWordCount;
        }

        if (_results.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(word, out var isCorrect))
        {
            return isCorrect;
        }

        var text = word.ToString();
        isCorrect = Check(text);
        _results.Add(text, isCorrect);
        return isCorrect;
    }

    private bool Check(string word)
    {
        var text = Simplify(word);
        if (_ignoredWords.Contains(word) || _personalWords?.Contains(text) is true)
        {
            return true;
        }

        if (SpellingDictionary.FindScript(text) is not { } script)
        {
            return true;
        }

        var isKnown = false;
        foreach (var dictionary in _dictionaries)
        {
            if (!dictionary.Knows(script))
            {
                continue;
            }

            isKnown = true;
            if (Contains(dictionary, text))
            {
                return true;
            }
        }

        return !isKnown;
    }

    private static bool Contains(SpellingDictionary dictionary, string word)
    {
        if (dictionary.Contains(word))
        {
            return true;
        }

        // Many dictionaries only know the simple form of the apostrophe.
        var usualWord = word.Replace(CurlyApostrophe, Apostrophe);
        if (!usualWord.Contains(Apostrophe))
        {
            return false;
        }

        if (dictionary.Contains(usualWord))
        {
            return true;
        }

        // In some languages, an apostrophe connects two words, as in "dell'arte".
        foreach (var part in usualWord.Split(Apostrophe))
        {
            if (part.Length < 2 || !dictionary.Contains(part))
            {
                return false;
            }
        }

        return true;
    }

    private static string Simplify(string word)
    {
        return word.Replace(SoftHyphen, "", StringComparison.Ordinal);
    }
}
