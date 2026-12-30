using System;
using System.Runtime.InteropServices;

namespace HyperText.Painting.Fonts;

// The functions of the library "fontconfig", which knows the fonts on Linux. Skia needs it too, so it is always there.
internal static partial class NativeFontConfig
{
    public const string Family = "family";
    public const string File = "file";
    public const string Index = "index";
    public const string FontFormat = "fontformat";
    public const string FontWrapper = "fontwrapper";
    public const string Language = "lang";
    public const string Scalable = "scalable";
    public const string Slant = "slant";
    public const string Weight = "weight";
    public const string Width = "width";
    public const string CharacterSet = "charset";
    public const string FullName = "fullname";
    public const string PostScriptName = "postscriptname";

    // The name on Linux. The number is that of the interface, which has not changed for decades.
    private const string LibraryName = "libfontconfig.so.1";

    private const int Success = 0;
    private const int MatchPattern = 0;

    public static bool IsAvailable => NativeLibrary.TryLoad(LibraryName, out _);

    public static nint CreatePattern()
    {
        return FcPatternCreate();
    }

    public static void DestroyPattern(nint pattern)
    {
        FcPatternDestroy(pattern);
    }

    public static void Add(nint pattern, string property, string value)
    {
        FcPatternAddString(pattern, property, value);
    }

    public static void Add(nint pattern, string property, int value)
    {
        FcPatternAddInteger(pattern, property, value);
    }

    public static void Add(nint pattern, string property, bool value)
    {
        var number = value
            ? 1
            : 0;
        FcPatternAddBool(pattern, property, number);
    }

    public static void Remove(nint pattern, string property)
    {
        FcPatternDel(pattern, property);
    }

    public static string? GetText(nint pattern, string property, int index = 0)
    {
        return FcPatternGetString(pattern, property, index, out var text) == Success
            ? Marshal.PtrToStringUTF8(text)
            : null;
    }

    public static int? GetNumber(nint pattern, string property)
    {
        return FcPatternGetInteger(pattern, property, 0, out var number) == Success
            ? number
            : null;
    }

    public static bool? GetFlag(nint pattern, string property)
    {
        return FcPatternGetBool(pattern, property, 0, out var flag) == Success
            ? flag != 0
            : null;
    }

    // The characters of a font. The set belongs to the pattern.
    public static nint GetCharacterSet(nint pattern)
    {
        return FcPatternGetCharSet(pattern, CharacterSet, 0, out var set) == Success
            ? set
            : 0;
    }

    public static bool HasCharacter(nint set, int character)
    {
        return FcCharSetHasChar(set, (uint)character) != 0;
    }

    // Applies the settings of the system and of the user.
    public static void Substitute(nint pattern)
    {
        FcConfigSubstitute(0, pattern, MatchPattern);
        FcDefaultSubstitute(pattern);
    }

    // The best font. The caller has to destroy the result.
    public static nint Match(nint pattern)
    {
        return FcFontMatch(0, pattern, out _);
    }

    // All fonts, with the best one first. The result is a set that the caller has to destroy.
    public static nint Sort(nint pattern)
    {
        return FcFontSort(0, pattern, 0, 0, out _);
    }

    // The fonts that have all properties of the pattern, in any order. The new patterns only contain the other properties. The caller has to
    // destroy the result.
    public static nint ListAll(nint pattern, params ReadOnlySpan<string> properties)
    {
        var objects = FcObjectSetCreate();
        foreach (var property in properties)
        {
            FcObjectSetAdd(objects, property);
        }

        var set = FcFontList(0, pattern, objects);
        FcObjectSetDestroy(objects);
        return set;
    }

    public static void DestroySet(nint set)
    {
        FcFontSetDestroy(set);
    }

    // The patterns in a set, which starts with two numbers and a pointer to the list.
    public static nint[] GetPatterns(nint set)
    {
        const int ListOffset = 2 * sizeof(int);
        var patterns = new nint[Marshal.ReadInt32(set)];
        if (patterns.Length > 0)
        {
            Marshal.Copy(Marshal.ReadIntPtr(set, ListOffset), patterns, 0, patterns.Length);
        }

        return patterns;
    }

    [LibraryImport(LibraryName)]
    private static partial nint FcPatternCreate();

    [LibraryImport(LibraryName)]
    private static partial void FcPatternDestroy(nint pattern);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternAddString(nint pattern, string property, string value);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternAddInteger(nint pattern, string property, int value);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternAddBool(nint pattern, string property, int value);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternDel(nint pattern, string property);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternGetString(nint pattern, string property, int index, out nint value);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternGetInteger(nint pattern, string property, int index, out int value);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternGetBool(nint pattern, string property, int index, out int value);

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcPatternGetCharSet(nint pattern, string property, int index, out nint set);

    [LibraryImport(LibraryName)]
    private static partial int FcCharSetHasChar(nint set, uint character);

    [LibraryImport(LibraryName)]
    private static partial int FcConfigSubstitute(nint configuration, nint pattern, int kind);

    [LibraryImport(LibraryName)]
    private static partial void FcDefaultSubstitute(nint pattern);

    [LibraryImport(LibraryName)]
    private static partial nint FcFontMatch(nint configuration, nint pattern, out int result);

    [LibraryImport(LibraryName)]
    private static partial nint FcFontSort(nint configuration, nint pattern, int trims, nint characterSets, out int result);

    [LibraryImport(LibraryName)]
    private static partial void FcFontSetDestroy(nint set);

    [LibraryImport(LibraryName)]
    private static partial nint FcFontList(nint configuration, nint pattern, nint objects);

    [LibraryImport(LibraryName)]
    private static partial nint FcObjectSetCreate();

    [LibraryImport(LibraryName, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int FcObjectSetAdd(nint objects, string property);

    [LibraryImport(LibraryName)]
    private static partial void FcObjectSetDestroy(nint objects);
}
