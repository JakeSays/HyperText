using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using HarfBuzzSharp;
using HyperText.Parsing;
using WeCantSpell.Hunspell;

namespace HyperText.Editing.Spelling;

// The words of a language, from two files in the format of Hunspell. Several threads can use the
// same object.
internal sealed class SpellingDictionary
{
    private readonly WordList _words;

    // The scripts of the language. An English dictionary is useless for Russian words.
    private readonly HashSet<uint> _scripts;

    // The small letters that the words consist of
    public char[] Letters { get; }

    // How common the words are, or an empty list if this is not known
    public WordFrequencies Frequencies { get; }

    private SpellingDictionary(WordList words, HashSet<uint> scripts, char[] letters, WordFrequencies frequencies)
    {
        _words = words;
        _scripts = scripts;
        Letters = letters;
        Frequencies = frequencies;
    }

    // Reads the file with the rules, whose name ends with "aff", and the one with the words, whose
    // name ends with "dic".
    public static SpellingDictionary Parse(ReadOnlySpan<byte> rules, ReadOnlySpan<byte> words, WordFrequencies? frequencies = null)
    {
        const string EncodingKeyword = "SET ";
        const string UsualEncoding = "SET UTF-8";

        // Many dictionaries still use encodings that .NET only knows after a global registration.
        // Our own decoder knows all of them.
        var ruleText = Encoding.Latin1.GetString(rules);
        var lines = ruleText.Split('\n');
        var index = Array.FindIndex(lines, static line => line.StartsWith(EncodingKeyword, StringComparison.Ordinal));
        var encoding = index < 0
            ? "iso-8859-1"
            : FindLabel(lines[index][EncodingKeyword.Length..].Trim());
        lines = HtmlDecoder.Decode(rules, encoding).Text.Split('\n');
        if (index >= 0)
        {
            lines[index] = UsualEncoding;
        }
        else
        {
            lines[0] = UsualEncoding + "\n" + lines[0];
        }

        var wordText = HtmlDecoder.Decode(words, encoding).Text;
        using var ruleStream = CreateStream(string.Join('\n', lines));
        using var wordStream = CreateStream(wordText);
        return new SpellingDictionary(
            WordList.CreateFromStreams(wordStream, ruleStream),
            FindScripts(wordText),
            FindLetters(wordText),
            frequencies ?? WordFrequencies.Empty);
    }

    // Whether the dictionary covers words in this script.
    public bool Knows(uint script)
    {
        return _scripts.Contains(script);
    }

    public bool Contains(string word)
    {
        return _words.Check(word);
    }

    // Whether a word is correct and suitable as a suggestion. Offensive words are correct, but have
    // a mark in the dictionary.
    public bool CanSuggest(string word)
    {
        var result = _words.CheckDetails(word);
        if (!result.Correct)
        {
            return false;
        }

        // A word can have several entries, for example an additional one for compounds.
        var root = string.IsNullOrEmpty(result.Root)
            ? word
            : result.Root;
        var entries = _words[root];
        foreach (var entry in entries)
        {
            if (!entry.ContainsFlag(_words.Affix.NoSuggest))
            {
                return true;
            }
        }

        return entries.Length == 0;
    }

    // The words that Hunspell finds with its own rules, which are different for each language
    public IEnumerable<string> Suggest(string word, CancellationToken cancellationToken)
    {
        return _words.Suggest(word, cancellationToken);
    }

    // The script of the first letter that belongs to one, or null
    public static uint? FindScript(ReadOnlySpan<char> word)
    {
        foreach (var character in word.EnumerateRunes())
        {
            if (!Rune.IsLetter(character))
            {
                continue;
            }

            var script = UnicodeFunctions.Default.GetScript(character.Value);
            if (script != Script.Common && script != Script.Inherited)
            {
                return script;
            }
        }

        return null;
    }

    // The labels of some encodings in dictionaries are unusual.
    private static string FindLabel(string name)
    {
        const string ShortPrefix = "ISO8859-";
        const string LongPrefix = "iso-8859-";
        const string MicrosoftPrefix = "microsoft-cp";
        const string WindowsPrefix = "windows-";
        const string ThaiPrefix = "TIS620";
        const string ThaiLabel = "tis-620";
        if (name.StartsWith(ShortPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return LongPrefix + name[ShortPrefix.Length..];
        }

        if (name.StartsWith(MicrosoftPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return WindowsPrefix + name[MicrosoftPrefix.Length..];
        }

        return name.StartsWith(ThaiPrefix, StringComparison.OrdinalIgnoreCase)
            ? ThaiLabel
            : name;
    }

    private static MemoryStream CreateStream(string text)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(text));
    }

    // Letters from words of other languages are rare, so they are left out. Behind a slash, each
    // line contains marks for the rules.
    private static char[] FindLetters(string words)
    {
        const int MinimumShare = 10_000;
        const char Apostrophe = '\'';
        var counts = new Dictionary<char, int>();
        var total = 0;
        foreach (var line in words.AsSpan().EnumerateLines())
        {
            var end = line.IndexOf('/');
            var word = end < 0
                ? line
                : line[..end];
            foreach (var character in word)
            {
                if (char.IsLetter(character))
                {
                    var letter = char.ToLowerInvariant(character);
                    counts[letter] = counts.GetValueOrDefault(letter) + 1;
                    total++;
                }
            }
        }

        var letters = new List<char> { Apostrophe };
        foreach (var (letter, count) in counts)
        {
            if ((long)count * MinimumShare >= total)
            {
                letters.Add(letter);
            }
        }

        return [.. letters];
    }

    // Looks at some words from the whole file. Single words in another script, such as a Greek
    // letter, do not count.
    private static HashSet<uint> FindScripts(string words)
    {
        const int SampleCount = 1000;
        const int MinimumShare = 20;
        var counts = new Dictionary<uint, int>();
        var total = 0;
        var distance = int.Max(1, words.Length / SampleCount);
        for (var i = 0; i < words.Length; i += distance)
        {
            // The rest of the line is enough. After it, the next word starts.
            var end = words.IndexOf('\n', i);
            var line = end < 0
                ? words.AsSpan(i)
                : words.AsSpan(i, end - i);
            if (FindScript(line) is { } script)
            {
                counts[script] = counts.GetValueOrDefault(script) + 1;
                total++;
            }
        }

        var scripts = new HashSet<uint>();
        foreach (var (script, count) in counts)
        {
            if (count * MinimumShare >= total)
            {
                scripts.Add(script);
            }
        }

        return scripts;
    }
}
