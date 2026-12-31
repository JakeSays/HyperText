using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text;

namespace HyperText.Editing.Spelling;

// The place of a dictionary
internal sealed class DictionarySource
{
    private const string RuleExtension = ".aff";
    private const string WordExtension = ".dic";

    // This file is optional. Hunspell itself does not know it.
    private const string FrequencyExtension = ".freq";
    private const char FileSeparator = '_';
    private const char LanguageSeparator = '-';
    private const string BuiltInLanguage = "en-US";

    // For example "de-AT"
    public string Language { get; }

    // The common start of the paths of both files, or null for the dictionary that is a part of the
    // editor
    public string? FilePath { get; }

    private DictionarySource(string language, string? filePath)
    {
        Language = language;
        FilePath = filePath;
    }

    // Finds the dictionary for a language, or the closest one. For example, "de" and "de-LI" can
    // both lead to "de-DE". The result is null if the language is not available at all.
    public static DictionarySource? Find(string language, ImmutableArray<string> folders)
    {
        var sources = FindAll(folders);
        var tag = language.Replace(FileSeparator, LanguageSeparator);
        var root = FindRoot(tag);
        var usualTag = AreEqual(root, FindRoot(BuiltInLanguage))
            ? BuiltInLanguage
            : $"{root}{LanguageSeparator}{root}";
        return sources.Find(source => AreEqual(source.Language, tag))
            ?? sources.Find(source => AreEqual(source.Language, root))
            ?? sources.Find(source => AreEqual(source.Language, usualTag))
            ?? sources.Find(source => AreEqual(FindRoot(source.Language), root));
    }

    // All available dictionaries, each language only once. The folders of the host come first, and
    // those of the system last.
    public static List<DictionarySource> FindAll(ImmutableArray<string> folders)
    {
        var sources = new List<DictionarySource>();
        foreach (var folder in folders)
        {
            AddFolder(folder, sources);
        }

        AddSource(new DictionarySource(BuiltInLanguage, null), sources);
        foreach (var folder in FindSystemFolders())
        {
            AddFolder(folder, sources);
        }

        return sources;
    }

    public SpellingDictionary Load()
    {
        if (FilePath is null)
        {
            var frequencies = WordFrequencies.Parse(Encoding.UTF8.GetString(ReadResource(FrequencyExtension)));
            return SpellingDictionary.Parse(ReadResource(RuleExtension), ReadResource(WordExtension), frequencies);
        }

        var frequencyPath = FilePath + FrequencyExtension;
        var ownFrequencies = File.Exists(frequencyPath)
            ? WordFrequencies.Parse(File.ReadAllText(frequencyPath))
            : null;
        return SpellingDictionary.Parse(File.ReadAllBytes(FilePath + RuleExtension), File.ReadAllBytes(FilePath + WordExtension), ownFrequencies);
    }

    private static byte[] ReadResource(string extension)
    {
        var name = BuiltInLanguage.Replace(LanguageSeparator, FileSeparator) + extension;
        using var stream = typeof(DictionarySource).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The resource '{name}' is missing.");
        var content = new byte[stream.Length];
        stream.ReadExactly(content);
        return content;
    }

    private static bool AreEqual(string first, string second)
    {
        return first.Equals(second, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRoot(string language)
    {
        var end = language.IndexOf(LanguageSeparator);
        return end < 0
            ? language
            : language[..end];
    }

    // The folders where applications share dictionaries
    private static List<string> FindSystemFolders()
    {
        if (OperatingSystem.IsLinux())
        {
            return ["/usr/share/hunspell", "/usr/share/myspell", "/usr/share/myspell/dicts"];
        }

        if (OperatingSystem.IsMacOS())
        {
            const string FolderName = "Library/Spelling";
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return [Path.Combine(home, FolderName), "/" + FolderName];
        }

        return [];
    }

    private static void AddFolder(string folder, List<DictionarySource> sources)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        var files = Directory.GetFiles(folder, "*" + RuleExtension);
        Array.Sort(files, StringComparer.Ordinal);
        foreach (var file in files)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var path = Path.Combine(folder, name);
            if (IsLanguage(name) && File.Exists(path + WordExtension))
            {
                AddSource(new DictionarySource(name.Replace(FileSeparator, LanguageSeparator), path), sources);
            }
        }
    }

    private static void AddSource(DictionarySource source, List<DictionarySource> sources)
    {
        if (!sources.Exists(other => AreEqual(other.Language, source.Language)))
        {
            sources.Add(source);
        }
    }

    // Some folders also contain variants such as "de_DE_frami", and files for other purposes such
    // as "hyph_de".
    private static bool IsLanguage(string name)
    {
        const int ShortRoot = 2;
        const int LongRoot = 3;
        const int ShortRegion = 2;
        const int LongRegion = 3;
        const int ScriptLength = 4;
        const int MaximumPartCount = 3;
        var parts = name.Split(FileSeparator, LanguageSeparator);
        if (parts.Length > MaximumPartCount || parts[0].Length is not (ShortRoot or LongRoot))
        {
            return false;
        }

        for (var i = 1; i < parts.Length; i++)
        {
            var isScript = i == 1 && parts[i].Length == ScriptLength;
            var isRegion = i == parts.Length - 1 && parts[i].Length is ShortRegion or LongRegion;
            if (!isScript && !isRegion)
            {
                return false;
            }
        }

        return true;
    }
}
