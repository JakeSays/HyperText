using System;
using System.Linq;
using Avalonia.Media;
using HyperText.Painting.Fonts;

namespace HyperText.Controls.Html;

// The font of the application, which the word "system-ui" stands for
internal static class ApplicationFont
{
    private static readonly Lazy<string?> Name = new(FindName);

    // An application can contain a font that is not installed. The name is null then, and the operating system decides.
    public static string? FamilyName => Name.Value;

    // The first font is for text that lacks any other font. It is null for the usual one.
    public static FontSettings CreateSettings(string? standard)
    {
        return new FontSettings(standard, systemInterface: FamilyName);
    }

    private static string? FindName()
    {
        var manager = FontManager.Current;
        var name = manager.DefaultFontFamily.Name;
        return manager.SystemFonts.Any(family => family.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ? name
            : null;
    }
}
