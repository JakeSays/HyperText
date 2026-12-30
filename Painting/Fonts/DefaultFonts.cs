using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using HyperText.Css;

namespace HyperText.Painting.Fonts;

// The fonts of Chrome for "serif" and the other general families of CSS on the current system.
internal static class DefaultFonts
{
    private const string ResourceName = "DefaultFonts.txt";
    private const char CommentMark = '#';

    private static readonly Lazy<Dictionary<(FontScript Script, CssValueKeyword Name), ImmutableArray<string>>> Fonts = new(Load);

    // The first installed font counts. The result is empty if the script does not have fonts of its own for this name.
    public static ImmutableArray<string> Find(FontScript script, CssValueKeyword name)
    {
        if (Fonts.Value.TryGetValue((script, name), out var fonts))
        {
            return fonts;
        }

        return script is FontScript.Nastaliq
            ? Find(FontScript.Arabic, name)
            : [];
    }

    private static Dictionary<(FontScript Script, CssValueKeyword Name), ImmutableArray<string>> Load()
    {
        using var stream = typeof(DefaultFonts).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource '{ResourceName}' does not exist.");
        using var reader = new StreamReader(stream);
        var system = FindSystem();
        var fonts = new Dictionary<(FontScript Script, CssValueKeyword Name), ImmutableArray<string>>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == CommentMark)
            {
                continue;
            }

            const int PartCount = 4;
            var parts = line.Split(' ', PartCount);
            if (parts[0] == system)
            {
                fonts.Add((Enum.Parse<FontScript>(parts[1]), ParseName(parts[2])), [.. parts[3].Split(", ")]);
            }
        }

        return fonts;
    }

    // The fonts for Linux are also the best guess for all others.
    private static string FindSystem()
    {
        if (OperatingSystem.IsWindows())
        {
            return "Windows";
        }

        return OperatingSystem.IsMacOS()
            ? "MacOS"
            : "Linux";
    }

    private static CssValueKeyword ParseName(string name)
    {
        return name switch
        {
            "initial" => CssValueKeyword.Initial,
            "serif" => CssValueKeyword.Serif,
            "sans-serif" => CssValueKeyword.SansSerif,
            "monospace" => CssValueKeyword.Monospace,
            "cursive" => CssValueKeyword.Cursive,
            "fantasy" => CssValueKeyword.Fantasy,
            "math" => CssValueKeyword.Math,
            _ => throw new InvalidDataException($"The name '{name}' does not stand for a font."),
        };
    }
}
