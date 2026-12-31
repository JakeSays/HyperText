using System;
using System.Collections.Immutable;
using HyperText.Css;

namespace HyperText.Fonts;

// The fonts that the host chose for the general names of CSS, such as "serif". The defaults are
// those of Chrome.
internal sealed class FontSettings : IEquatable<FontSettings>
{
    // The font for text if nothing else defines one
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
        string? standard = null,
        string? serif = null,
        string? sansSerif = null,
        string? monospace = null,
        string? cursive = null,
        string? fantasy = null,
        string? math = null,
        string? systemInterface = null)
    {
        Standard = standard ?? GetDefault(CssValueKeyword.Initial);
        Serif = serif ?? GetDefault(CssValueKeyword.Serif);
        SansSerif = sansSerif ?? GetDefault(CssValueKeyword.SansSerif);
        Monospace = monospace ?? GetDefault(CssValueKeyword.Monospace);
        Cursive = cursive ?? GetDefault(CssValueKeyword.Cursive);
        Fantasy = fantasy ?? GetDefault(CssValueKeyword.Fantasy);
        Math = math ?? GetDefault(CssValueKeyword.Math);
        SystemInterface = systemInterface ?? FindSystemInterface();
    }

    // The same settings with another font for text if nothing else defines one
    public FontSettings WithStandard(string family)
    {
        return family == Standard
            ? this
            : new FontSettings(family, Serif, SansSerif, Monospace, Cursive, Fantasy, Math, SystemInterface);
    }

    // The first installed font counts. As in Chrome, the choice of the host does not count for a
    // script with fonts of its own.
    public ImmutableArray<string> GetFamilies(CssValueKeyword name, FontScript script)
    {
        var usualName = name is CssValueKeyword.WebkitBody
            ? CssValueKeyword.Initial
            : name;
        return script is not FontScript.Common && DefaultFonts.Find(script, usualName) is { IsEmpty: false } fonts
            ? fonts
            : [GetFamily(name)];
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

    private static string GetDefault(CssValueKeyword name)
    {
        return DefaultFonts.Find(FontScript.Common, name)[0];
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

    private string GetFamily(CssValueKeyword name)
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
}
