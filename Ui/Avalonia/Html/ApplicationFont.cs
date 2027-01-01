using System;
using System.Linq;
using Avalonia.Media;

namespace HyperText.Ui.Avalonia.Html;

// The font of the application, which the word "system-ui" stands for
internal static class ApplicationFont
{
    private static readonly Lazy<string?> Name = new(FindName);

    // An application can contain a font that is not installed. The name is null then, and the
    // operating system decides.
    public static string? FamilyName => Name.Value;

    private static string? FindName()
    {
        var manager = FontManager.Current;
        var name = manager.DefaultFontFamily.Name;
        return manager.SystemFonts.Any(family => family.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ? name
            : null;
    }
}
