using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Threading;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Spelling;

// Decides whether words are correct. If there are several languages, one of them is enough.
internal sealed class SpellChecker
{
    // A long message has about 20,000 different words at most.
    public const int DefaultMaximumWordCount = 100_000;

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

    // Changes whenever words can have become correct.
    public int Version => _ignoredWords.Count + (_personalWords?.WordCount ?? 0);

    public SpellChecker(
        ImmutableArray<SpellingDictionary> dictionaries,
        PersonalDictionary? personalWords,
        int maximumWordCount = DefaultMaximumWordCount)
    {
        _dictionaries = dictionaries;
        _personalWords = personalWords;
        _maximumWordCount = maximumWordCount;
    }

    // Loads the dictionaries of some languages. If the host does not choose any, the language of
    // the system counts. The result is null if all of them lack a dictionary.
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

    // The places of all misspelled words in a text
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

    // Does not mark a word anymore in this message.
    public void Ignore(string word)
    {
        _ignoredWords.Add(word);
        _results.Clear();
    }

    // Adds a word for all messages. The caller can do this in the background.
    public void AddToDictionary(string word)
    {
        _personalWords?.Add(word);
    }

    // The most likely words for a misspelled one. This can last some time, so the caller should do
    // it in the background.
    public List<string> Suggest(string word, int maximumCount, CancellationToken cancellationToken)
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
