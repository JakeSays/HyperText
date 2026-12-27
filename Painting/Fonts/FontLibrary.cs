using System;
using System.Collections.Generic;
using System.Threading;
using SkiaSharp;

namespace Std.Html.Painting.Fonts;

// The fonts of the system. The search for a font is slow, so all documents share one library.
internal sealed class FontLibrary
{
    // The language that stands for colorful pictures in the search for a font
    private const string EmojiLanguage = "und-Zsye";

    public static readonly FontLibrary Shared = new();

    private readonly Lock _lock = new();
    private readonly SystemFonts _system = SystemFonts.Create();
    private readonly Dictionary<FamilyKey, FontFace?> _families = [];
    private readonly Dictionary<CharacterKey, FontFace?> _fallbacks = [];
    private readonly Dictionary<nint, FontFace> _faces = [];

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

    // Finds a font that has a character, because the fonts of the document lack it.
    public FontFace? FindFallback(int character, FontTraits traits, string language, bool isEmoji)
    {
        var usedLanguage = isEmoji
            ? EmojiLanguage
            : language;
        var key = new CharacterKey(character, traits, usedLanguage);
        lock (_lock)
        {
            if (!_fallbacks.TryGetValue(key, out var face))
            {
                face = CreateFace(_system.FindFallback(character, traits, usedLanguage));
                _fallbacks.Add(key, face);
            }

            return face;
        }
    }

    // The font for everything else. It always exists, but can be empty on a system without fonts.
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

    private readonly struct CharacterKey : IEquatable<CharacterKey>
    {
        private readonly int _character;
        private readonly FontTraits _traits;
        private readonly string _language;

        public CharacterKey(int character, FontTraits traits, string language)
        {
            _character = character;
            _traits = traits;
            _language = language;
        }

        public bool Equals(CharacterKey other)
        {
            return _character == other._character && _traits.Equals(other._traits) && _language == other._language;
        }

        public override bool Equals(object? obj)
        {
            return obj is CharacterKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_character, _traits, _language);
        }
    }
}
