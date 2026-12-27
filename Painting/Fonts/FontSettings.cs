using System;
using Std.Html.Css;

namespace Std.Html.Painting.Fonts;

// The fonts that the host chose for the general names of CSS, such as "serif". The defaults are those of Chrome.
internal sealed class FontSettings : IEquatable<FontSettings>
{
    private const string DefaultSerif = "Times New Roman";
    private const string DefaultSansSerif = "Arial";
    private const string DefaultCursive = "Comic Sans MS";
    private const string DefaultFantasy = "Impact";
    private const string DefaultMath = "Latin Modern Math";

    // The font for text without any other font
    public string Standard { get; }

    public string Serif { get; }

    public string SansSerif { get; }

    public string Monospace { get; }

    public string Cursive { get; }

    public string Fantasy { get; }

    public string Math { get; }

    // The font of the menus of the desktop
    public string SystemInterface { get; }

    public FontSettings(
        string standard = DefaultSerif,
        string serif = DefaultSerif,
        string sansSerif = DefaultSansSerif,
        string? monospace = null,
        string cursive = DefaultCursive,
        string fantasy = DefaultFantasy,
        string math = DefaultMath,
        string? systemInterface = null)
    {
        Standard = standard;
        Serif = serif;
        SansSerif = sansSerif;
        Monospace = monospace ?? FindMonospace();
        Cursive = cursive;
        Fantasy = fantasy;
        Math = math;
        SystemInterface = systemInterface ?? FindSystemInterface();
    }

    public string GetFamily(CssValueKeyword name)
    {
        return name switch
        {
            CssValueKeyword.Serif => Serif,
            CssValueKeyword.SansSerif => SansSerif,
            CssValueKeyword.Monospace => Monospace,
            CssValueKeyword.Cursive => Cursive,
            CssValueKeyword.Fantasy => Fantasy,
            CssValueKeyword.Math => Math,
            CssValueKeyword.SystemUi => SystemInterface,
            CssValueKeyword.WebkitBody or CssValueKeyword.Initial => Standard,
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, "The name does not stand for a font."),
        };
    }

    public bool Equals(FontSettings? other)
    {
        return other is not null
            && Standard == other.Standard
            && Serif == other.Serif
            && SansSerif == other.SansSerif
            && Monospace == other.Monospace
            && Cursive == other.Cursive
            && Fantasy == other.Fantasy
            && Math == other.Math
            && SystemInterface == other.SystemInterface;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as FontSettings);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Standard, Serif, SansSerif, Monospace, Cursive, Fantasy, Math, SystemInterface);
    }

    private static string FindMonospace()
    {
        if (OperatingSystem.IsWindows())
        {
            return "Consolas";
        }

        return OperatingSystem.IsMacOS()
            ? "Menlo"
            : "Monospace";
    }

    private static string FindSystemInterface()
    {
        if (OperatingSystem.IsWindows())
        {
            return "Segoe UI";
        }

        return OperatingSystem.IsMacOS()
            ? ".AppleSystemUIFont"
            : "sans";
    }
}
