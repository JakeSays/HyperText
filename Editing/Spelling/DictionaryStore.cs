using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace HyperText.Editing.Spelling;

// Shares dictionaries between all editors of an application, because each of them needs several
// megabytes.
internal static class DictionaryStore
{
    private static readonly Lock Guard = new();
    private static readonly Dictionary<string, WeakReference<SpellingDictionary>> Dictionaries = [];

    // The result is null if the files cannot be read.
    public static SpellingDictionary? Load(DictionarySource source)
    {
        var key = source.FilePath ?? "";
        lock (Guard)
        {
            if (Dictionaries.TryGetValue(key, out var reference) && reference.TryGetTarget(out var known))
            {
                return known;
            }

            try
            {
                var dictionary = source.Load();
                Dictionaries[key] = new WeakReference<SpellingDictionary>(dictionary);
                return dictionary;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
