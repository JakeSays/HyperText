using System;
using SkiaSharp;

namespace Std.Html.Painting.Fonts;

// The fonts that are installed. Each system has its own way to find a substitute for a missing one.
internal abstract class SystemFonts
{
    public static SystemFonts Create()
    {
        return OperatingSystem.IsLinux() && NativeFontConfig.IsAvailable
            ? new FontConfigFonts()
            : new SkiaSystemFonts();
    }

    // Finds the font of a family. The result is null if the system does not have the family or an equal one. An empty name
    // stands for the usual font of the system.
    public abstract SKTypeface? FindFamily(string name, FontTraits traits);

    // Finds a font that has a character. The language decides between fonts for the same character.
    public abstract SKTypeface? FindFallback(int character, FontTraits traits, string language);
}
