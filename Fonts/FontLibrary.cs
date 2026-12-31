using System;
using System.Collections.Generic;
using System.Threading;
using SkiaSharp;

namespace HyperText.Fonts;

// The fonts of the system, and those that an application has added. The search for a font is slow,
// so all documents share one library.
internal sealed class FontLibrary
{
    public static readonly FontLibrary Shared = new(SystemFonts.Create());

    private readonly Lock _lock = new();
    private readonly SystemFonts _system;
    private readonly Dictionary<FamilyKey, FontFace?> _families = [];
    private readonly Dictionary<string, FontFace?> _fullNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<FallbackRequest, FontFace?> _fallbacks = [];
    private readonly Dictionary<nint, FontFace> _faces = [];

    public FontLibrary(SystemFonts system)
    {
        _system = system;
    }

    // Finds a font of the system by the name of its family. The result is null if there is none.
    public FontFace? FindFamily(string name, FontTraits traits)
    {
        var key = new FamilyKey(name, traits);
        lock (_lock)
        {
            if (!_families.TryGetValue(key, out var face))
            {
                var typeface = _system.FindFamily(name, traits);
                if (typeface is null && EqualFamilies.FindAlternative(name) is { } alternative)
                {
                    typeface = _system.FindFamily(alternative, traits);
                }

                face = CreateFace(typeface);
                _families.Add(key, face);
            }

            return face;
        }
    }

    // Finds a single font for "local()" in a style sheet, for example "Arial Bold". The result is
    // null if there is none.
    public FontFace? FindByFullName(string name)
    {
        lock (_lock)
        {
            if (!_fullNames.TryGetValue(name, out var face))
            {
                face = CreateFace(_system.FindByFullName(name));
                _fullNames.Add(name, face);
            }

            return face;
        }
    }

    // Finds a font that has a character, because the fonts of the document lack it.
    public FontFace? FindFallback(FallbackRequest request)
    {
        lock (_lock)
        {
            if (!_fallbacks.TryGetValue(request, out var face))
            {
                face = CreateFace(_system.FindFallback(request));
                _fallbacks.Add(request, face);
            }

            return face;
        }
    }

    // The font for everything else. It always exists, but can be empty on a system that does not
    // have fonts.
    public FontFace GetDefaultFace(FontTraits traits)
    {
        return FindFamily("", traits) ?? CreateDefaultFace();
    }

    private FontFace CreateDefaultFace()
    {
        lock (_lock)
        {
            return CreateFace(SKTypeface.Default)!;
        }
    }

    // Different names can lead to the same font.
    private FontFace? CreateFace(SKTypeface? typeface)
    {
        if (typeface is null)
        {
            return null;
        }

        if (!_faces.TryGetValue(typeface.Handle, out var face))
        {
            face = new FontFace(typeface);
            _faces.Add(typeface.Handle, face);
        }

        return face;
    }

    private readonly struct FamilyKey : IEquatable<FamilyKey>
    {
        private readonly string _name;
        private readonly FontTraits _traits;

        public FamilyKey(string name, FontTraits traits)
        {
            _name = name;
            _traits = traits;
        }

        public bool Equals(FamilyKey other)
        {
            return string.Equals(_name, other._name, StringComparison.OrdinalIgnoreCase) && _traits.Equals(other._traits);
        }

        public override bool Equals(object? obj)
        {
            return obj is FamilyKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(_name), _traits);
        }
    }
}
