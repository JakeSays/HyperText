using System;
using HyperText.Painting.Fonts.Windows;
using SkiaSharp;

namespace HyperText.Painting.Fonts;

// The fonts that are installed. Each system has its own way to find a substitute for a missing one.
internal abstract class SystemFonts
{
    public static SystemFonts Create()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsFonts();
        }

        return OperatingSystem.IsLinux() && NativeFontConfig.IsAvailable
            ? new FontConfigFonts()
            : new SkiaSystemFonts();
    }

    // Finds the font of a family. The result is null if the system does not have the family or an equal one. An empty name
    // stands for the usual font of the system.
    public abstract SKTypeface? FindFamily(string name, FontTraits traits);

    // Finds a single font by its complete name, such as "Arial Bold Italic", or by its name in PostScript.
    public abstract SKTypeface? FindByFullName(string name);

    // Finds a font that has a character.
    public abstract SKTypeface? FindFallback(FallbackRequest request);
}
