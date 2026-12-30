// CodeGenerator produced this file from SvgElements.txt. Change that file and run the tool again.

using System;

namespace HyperText.Parsing;

// Restores the case of a name, because the tokenizer reports every name in lower case.
internal static class SvgElementCase
{
    // The comparison is exact, so HTML text has to be in lower case already.
    public static string? Find(ReadOnlySpan<char> name)
    {
        switch (name.Length)
        {
            case 6:
                return FindWithLength6(name);
            case 7:
                return FindWithLength7(name);
            case 8:
                return FindWithLength8(name);
            case 11:
                return FindWithLength11(name);
            case 12:
                return FindWithLength12(name);
            case 13:
                return FindWithLength13(name);
            case 14:
                return FindWithLength14(name);
            case 16:
                return FindWithLength16(name);
            case 17:
                return FindWithLength17(name);
            case 18:
                return FindWithLength18(name);
            case 19:
                return FindWithLength19(name);
            default:
                return null;
        }
    }

    private static string? FindWithLength6(ReadOnlySpan<char> name)
    {
        if (name is ['f', 'e', 't', 'i', 'l', 'e'])
        {
            return "feTile";
        }

        return null;
    }

    private static string? FindWithLength7(ReadOnlySpan<char> name)
    {
        switch (name[6])
        {
            case 'a':
                if (name is ['f', 'e', 'f', 'u', 'n', 'c', _])
                {
                    return "feFuncA";
                }

                return null;
            case 'b':
                if (name is ['f', 'e', 'f', 'u', 'n', 'c', _])
                {
                    return "feFuncB";
                }

                return null;
            case 'd':
                switch (name[2])
                {
                    case 'b':
                        if (name is ['f', 'e', _, 'l', 'e', 'n', _])
                        {
                            return "feBlend";
                        }

                        return null;
                    case 'f':
                        if (name is ['f', 'e', _, 'l', 'o', 'o', _])
                        {
                            return "feFlood";
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[2])
                {
                    case 'i':
                        if (name is ['f', 'e', _, 'm', 'a', 'g', _])
                        {
                            return "feImage";
                        }

                        return null;
                    case 'm':
                        if (name is ['f', 'e', _, 'e', 'r', 'g', _])
                        {
                            return "feMerge";
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['f', 'e', 'f', 'u', 'n', 'c', _])
                {
                    return "feFuncG";
                }

                return null;
            case 'r':
                if (name is ['f', 'e', 'f', 'u', 'n', 'c', _])
                {
                    return "feFuncR";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength8(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                if (name is [_, 'l', 't', 'g', 'l', 'y', 'p', 'h'])
                {
                    return "altGlyph";
                }

                return null;
            case 'c':
                if (name is [_, 'l', 'i', 'p', 'p', 'a', 't', 'h'])
                {
                    return "clipPath";
                }

                return null;
            case 'f':
                if (name is [_, 'e', 'o', 'f', 'f', 's', 'e', 't'])
                {
                    return "feOffset";
                }

                return null;
            case 'g':
                if (name is [_, 'l', 'y', 'p', 'h', 'r', 'e', 'f'])
                {
                    return "glyphRef";
                }

                return null;
            case 't':
                if (name is [_, 'e', 'x', 't', 'p', 'a', 't', 'h'])
                {
                    return "textPath";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength11(ReadOnlySpan<char> name)
    {
        switch (name[2])
        {
            case 'c':
                if (name is ['f', 'e', _, 'o', 'm', 'p', 'o', 's', 'i', 't', 'e'])
                {
                    return "feComposite";
                }

                return null;
            case 'm':
                if (name is ['f', 'e', _, 'e', 'r', 'g', 'e', 'n', 'o', 'd', 'e'])
                {
                    return "feMergeNode";
                }

                return null;
            case 's':
                if (name is ['f', 'e', _, 'p', 'o', 't', 'l', 'i', 'g', 'h', 't'])
                {
                    return "feSpotLight";
                }

                return null;
            case 't':
                if (name is ['a', 'l', _, 'g', 'l', 'y', 'p', 'h', 'd', 'e', 'f'])
                {
                    return "altGlyphDef";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength12(ReadOnlySpan<char> name)
    {
        switch (name[6])
        {
            case 'e':
                if (name is ['a', 'n', 'i', 'm', 'a', 't', _, 'c', 'o', 'l', 'o', 'r'])
                {
                    return "animateColor";
                }

                return null;
            case 'h':
                if (name is ['f', 'e', 'm', 'o', 'r', 'p', _, 'o', 'l', 'o', 'g', 'y'])
                {
                    return "feMorphology";
                }

                return null;
            case 'p':
                if (name is ['a', 'l', 't', 'g', 'l', 'y', _, 'h', 'i', 't', 'e', 'm'])
                {
                    return "altGlyphItem";
                }

                return null;
            case 's':
                if (name is ['f', 'e', 'd', 'r', 'o', 'p', _, 'h', 'a', 'd', 'o', 'w'])
                {
                    return "feDropShadow";
                }

                return null;
            case 't':
                if (name is ['f', 'e', 'p', 'o', 'i', 'n', _, 'l', 'i', 'g', 'h', 't'])
                {
                    return "fePointLight";
                }

                return null;
            case 'u':
                if (name is ['f', 'e', 't', 'u', 'r', 'b', _, 'l', 'e', 'n', 'c', 'e'])
                {
                    return "feTurbulence";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength13(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case 'e':
                if (name is ['f', _, 'c', 'o', 'l', 'o', 'r', 'm', 'a', 't', 'r', 'i', 'x'])
                {
                    return "feColorMatrix";
                }

                return null;
            case 'n':
                if (name is ['a', _, 'i', 'm', 'a', 't', 'e', 'm', 'o', 't', 'i', 'o', 'n'])
                {
                    return "animateMotion";
                }

                return null;
            case 'o':
                if (name is ['f', _, 'r', 'e', 'i', 'g', 'n', 'o', 'b', 'j', 'e', 'c', 't'])
                {
                    return "foreignObject";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength14(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case 'l':
                if (name is ['r', 'a', 'd', 'i', 'a', _, 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return "radialGradient";
                }

                return null;
            case 'r':
                if (name is ['l', 'i', 'n', 'e', 'a', _, 'g', 'r', 'a', 'd', 'i', 'e', 'n', 't'])
                {
                    return "linearGradient";
                }

                return null;
            case 's':
                if (name is ['f', 'e', 'g', 'a', 'u', _, 's', 'i', 'a', 'n', 'b', 'l', 'u', 'r'])
                {
                    return "feGaussianBlur";
                }

                return null;
            case 't':
                if (name is ['f', 'e', 'd', 'i', 's', _, 'a', 'n', 't', 'l', 'i', 'g', 'h', 't'])
                {
                    return "feDistantLight";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength16(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                if (name is [_, 'n', 'i', 'm', 'a', 't', 'e', 't', 'r', 'a', 'n', 's', 'f', 'o', 'r', 'm'])
                {
                    return "animateTransform";
                }

                return null;
            case 'f':
                if (name is [_, 'e', 'c', 'o', 'n', 'v', 'o', 'l', 'v', 'e', 'm', 'a', 't', 'r', 'i', 'x'])
                {
                    return "feConvolveMatrix";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength17(ReadOnlySpan<char> name)
    {
        switch (name[4])
        {
            case 'f':
                if (name is ['f', 'e', 'd', 'i', _, 'f', 'u', 's', 'e', 'l', 'i', 'g', 'h', 't', 'i', 'n', 'g'])
                {
                    return "feDiffuseLighting";
                }

                return null;
            case 's':
                if (name is ['f', 'e', 'd', 'i', _, 'p', 'l', 'a', 'c', 'e', 'm', 'e', 'n', 't', 'm', 'a', 'p'])
                {
                    return "feDisplacementMap";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength18(ReadOnlySpan<char> name)
    {
        if (name is ['f', 'e', 's', 'p', 'e', 'c', 'u', 'l', 'a', 'r', 'l', 'i', 'g', 'h', 't', 'i', 'n', 'g'])
        {
            return "feSpecularLighting";
        }

        return null;
    }

    private static string? FindWithLength19(ReadOnlySpan<char> name)
    {
        if (name is ['f', 'e', 'c', 'o', 'm', 'p', 'o', 'n', 'e', 'n', 't', 't', 'r', 'a', 'n', 's', 'f', 'e', 'r'])
        {
            return "feComponentTransfer";
        }

        return null;
    }
}
