using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace HyperText.Editing.Spelling;

// The words that the user has added. They are in a text file with one word in each line, and all
// editors with the same file share them.
internal sealed class PersonalDictionary
{
    private static readonly Lock StoreGuard = new();
    private static readonly Dictionary<string, PersonalDictionary> Dictionaries = [];

    private readonly Lock _guard = new();
    private readonly string _path;
    private readonly HashSet<string> _words;

    // Changes whenever there is a new word.
    public int WordCount
    {
        get
        {
            lock (_guard)
            {
                return _words.Count;
            }
        }
    }

    private PersonalDictionary(string path)
    {
        _path = path;
        _words = Read(path);
    }

    public static PersonalDictionary Open(string path)
    {
        var fullPath = Path.GetFullPath(path);
        lock (StoreGuard)
        {
            if (!Dictionaries.TryGetValue(fullPath, out var dictionary))
            {
                dictionary = new PersonalDictionary(fullPath);
                Dictionaries.Add(fullPath, dictionary);
            }

            return dictionary;
        }
    }

    // A word in small letters also covers the start of a sentence.
    public bool Contains(string word)
    {
        lock (_guard)
        {
            return _words.Contains(word) || _words.Contains(word.ToLowerInvariant());
        }
    }

    // Adds a word and saves the file. If this is not possible, the word is only valid until the
    // application ends.
    public void Add(string word)
    {
        lock (_guard)
        {
            if (!_words.Add(word))
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllLines(_path, [word]);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The word is in the memory at least.
            }
        }
    }

    private static HashSet<string> Read(string path)
    {
        var words = new HashSet<string>();
        if (!File.Exists(path))
        {
            return words;
        }

        try
        {
            foreach (var line in File.ReadLines(path))
            {
                if (line.Trim() is { Length: > 0 } word)
                {
                    words.Add(word);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The other dictionaries still work.
        }

        return words;
    }
}
