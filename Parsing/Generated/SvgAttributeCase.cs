// CodeGenerator produced this file from SvgAttributes.txt. Change that file and run the tool again.

using System;

namespace HyperText.Parsing;

// Restores the case of a name, because the tokenizer reports every name in lower case.
internal static class SvgAttributeCase
{
    // The comparison is exact, so HTML text has to be in lower case already.
    public static string? Find(ReadOnlySpan<char> name)
    {
        switch (name.Length)
        {
            case 4:
                return FindWithLength4(name);
            case 7:
                return FindWithLength7(name);
            case 8:
                return FindWithLength8(name);
            case 9:
                return FindWithLength9(name);
            case 10:
                return FindWithLength10(name);
            case 11:
                return FindWithLength11(name);
            case 12:
                return FindWithLength12(name);
            case 13:
                return FindWithLength13(name);
            case 14:
                return FindWithLength14(name);
            case 15:
                return FindWithLength15(name);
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

    private static string? FindWithLength4(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'x':
                if (name is ['r', 'e', 'f', _])
                {
                    return "refX";
                }

                return null;
            case 'y':
                if (name is ['r', 'e', 'f', _])
                {
                    return "refY";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength7(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 't':
                switch (name[6])
                {
                    case 'x':
                        if (name is [_, 'a', 'r', 'g', 'e', 't', _])
                        {
                            return "targetX";
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'a', 'r', 'g', 'e', 't', _])
                        {
                            return "targetY";
                        }

                        return null;
                    default:
                        return null;
                }
            case 'v':
                if (name is [_, 'i', 'e', 'w', 'b', 'o', 'x'])
                {
                    return "viewBox";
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
            case 'c':
                if (name is [_, 'a', 'l', 'c', 'm', 'o', 'd', 'e'])
                {
                    return "calcMode";
                }

                return null;
            case 'e':
                if (name is [_, 'd', 'g', 'e', 'm', 'o', 'd', 'e'])
                {
                    return "edgeMode";
                }

                return null;
            case 'g':
                if (name is [_, 'l', 'y', 'p', 'h', 'r', 'e', 'f'])
                {
                    return "glyphRef";
                }

                return null;
            case 'k':
                if (name is [_, 'e', 'y', 't', 'i', 'm', 'e', 's'])
                {
                    return "keyTimes";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength9(ReadOnlySpan<char> name)
    {
        switch (name[8])
        {
            case 'r':
                if (name is ['r', 'e', 'p', 'e', 'a', 't', 'd', 'u', _])
                {
                    return "repeatDur";
                }

                return null;
            case 's':
                switch (name[0])
                {
                    case 'k':
                        if (name is [_, 'e', 'y', 'p', 'o', 'i', 'n', 't', _])
                        {
                            return "keyPoints";
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'a', 's', 'k', 'u', 'n', 'i', 't', _])
                        {
                            return "maskUnits";
                        }

                        return null;
                    default:
                        return null;
                }
            case 'x':
                if (name is ['p', 'o', 'i', 'n', 't', 's', 'a', 't', _])
                {
                    return "pointsAtX";
                }

                return null;
            case 'y':
                if (name is ['p', 'o', 'i', 'n', 't', 's', 'a', 't', _])
                {
                    return "pointsAtY";
                }

                return null;
            case 'z':
                if (name is ['p', 'o', 'i', 'n', 't', 's', 'a', 't', _])
                {
                    return "pointsAtZ";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength10(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'k':
                if (name is [_, 'e', 'y', 's', 'p', 'l', 'i', 'n', 'e', 's'])
                {
                    return "keySplines";
                }

                return null;
            case 'n':
                if (name is [_, 'u', 'm', 'o', 'c', 't', 'a', 'v', 'e', 's'])
                {
                    return "numOctaves";
                }

                return null;
            case 'p':
                if (name is [_, 'a', 't', 'h', 'l', 'e', 'n', 'g', 't', 'h'])
                {
                    return "pathLength";
                }

                return null;
            case 't':
                if (name is [_, 'e', 'x', 't', 'l', 'e', 'n', 'g', 't', 'h'])
                {
                    return "textLength";
                }

                return null;
            case 'v':
                if (name is [_, 'i', 'e', 'w', 't', 'a', 'r', 'g', 'e', 't'])
                {
                    return "viewTarget";
                }

                return null;
            case 'z':
                if (name is [_, 'o', 'o', 'm', 'a', 'n', 'd', 'p', 'a', 'n'])
                {
                    return "zoomAndPan";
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
            case 'a':
                if (name is ['s', 't', _, 'r', 't', 'o', 'f', 'f', 's', 'e', 't'])
                {
                    return "startOffset";
                }

                return null;
            case 'b':
                if (name is ['t', 'a', _, 'l', 'e', 'v', 'a', 'l', 'u', 'e', 's'])
                {
                    return "tableValues";
                }

                return null;
            case 'i':
                if (name is ['s', 't', _, 't', 'c', 'h', 't', 'i', 'l', 'e', 's'])
                {
                    return "stitchTiles";
                }

                return null;
            case 'l':
                if (name is ['f', 'i', _, 't', 'e', 'r', 'u', 'n', 'i', 't', 's'])
                {
                    return "filterUnits";
                }

                return null;
            case 'p':
                if (name is ['r', 'e', _, 'e', 'a', 't', 'c', 'o', 'u', 'n', 't'])
                {
                    return "repeatCount";
                }

                return null;
            case 'r':
                switch (name[6])
                {
                    case 'u':
                        if (name is ['m', 'a', _, 'k', 'e', 'r', _, 'n', 'i', 't', 's'])
                        {
                            return "markerUnits";
                        }

                        return null;
                    case 'w':
                        if (name is ['m', 'a', _, 'k', 'e', 'r', _, 'i', 'd', 't', 'h'])
                        {
                            return "markerWidth";
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['b', 'a', _, 'e', 'p', 'r', 'o', 'f', 'i', 'l', 'e'])
                {
                    return "baseProfile";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength12(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'd':
                if (name is ['s', 't', 'd', _, 'e', 'v', 'i', 'a', 't', 'i', 'o', 'n'])
                {
                    return "stdDeviation";
                }

                return null;
            case 'e':
                if (name is ['s', 'p', 'r', _, 'a', 'd', 'm', 'e', 't', 'h', 'o', 'd'])
                {
                    return "spreadMethod";
                }

                return null;
            case 'f':
                if (name is ['s', 'u', 'r', _, 'a', 'c', 'e', 's', 'c', 'a', 'l', 'e'])
                {
                    return "surfaceScale";
                }

                return null;
            case 'g':
                if (name is ['l', 'e', 'n', _, 't', 'h', 'a', 'd', 'j', 'u', 's', 't'])
                {
                    return "lengthAdjust";
                }

                return null;
            case 'k':
                if (name is ['m', 'a', 'r', _, 'e', 'r', 'h', 'e', 'i', 'g', 'h', 't'])
                {
                    return "markerHeight";
                }

                return null;
            case 'n':
                if (name is ['k', 'e', 'r', _, 'e', 'l', 'm', 'a', 't', 'r', 'i', 'x'])
                {
                    return "kernelMatrix";
                }

                return null;
            case 't':
                if (name is ['p', 'a', 't', _, 'e', 'r', 'n', 'u', 'n', 'i', 't', 's'])
                {
                    return "patternUnits";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength13(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                switch (name[9])
                {
                    case 'n':
                        if (name is [_, 't', 't', 'r', 'i', 'b', 'u', 't', 'e', _, 'a', 'm', 'e'])
                        {
                            return "attributeName";
                        }

                        return null;
                    case 't':
                        if (name is [_, 't', 't', 'r', 'i', 'b', 'u', 't', 'e', _, 'y', 'p', 'e'])
                        {
                            return "attributeType";
                        }

                        return null;
                    default:
                        return null;
                }
            case 'b':
                if (name is [_, 'a', 's', 'e', 'f', 'r', 'e', 'q', 'u', 'e', 'n', 'c', 'y'])
                {
                    return "baseFrequency";
                }

                return null;
            case 'c':
                if (name is [_, 'l', 'i', 'p', 'p', 'a', 't', 'h', 'u', 'n', 'i', 't', 's'])
                {
                    return "clipPathUnits";
                }

                return null;
            case 'g':
                if (name is [_, 'r', 'a', 'd', 'i', 'e', 'n', 't', 'u', 'n', 'i', 't', 's'])
                {
                    return "gradientUnits";
                }

                return null;
            case 'p':
                if (name is [_, 'r', 'e', 's', 'e', 'r', 'v', 'e', 'a', 'l', 'p', 'h', 'a'])
                {
                    return "preserveAlpha";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength14(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'p':
                if (name is [_, 'r', 'i', 'm', 'i', 't', 'i', 'v', 'e', 'u', 'n', 'i', 't', 's'])
                {
                    return "primitiveUnits";
                }

                return null;
            case 's':
                if (name is [_, 'y', 's', 't', 'e', 'm', 'l', 'a', 'n', 'g', 'u', 'a', 'g', 'e'])
                {
                    return "systemLanguage";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength15(ReadOnlySpan<char> name)
    {
        if (name is ['d', 'i', 'f', 'f', 'u', 's', 'e', 'c', 'o', 'n', 's', 't', 'a', 'n', 't'])
        {
            return "diffuseConstant";
        }

        return null;
    }

    private static string? FindWithLength16(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'k':
                if (name is [_, 'e', 'r', 'n', 'e', 'l', 'u', 'n', 'i', 't', 'l', 'e', 'n', 'g', 't', 'h'])
                {
                    return "kernelUnitLength";
                }

                return null;
            case 'm':
                if (name is [_, 'a', 's', 'k', 'c', 'o', 'n', 't', 'e', 'n', 't', 'u', 'n', 'i', 't', 's'])
                {
                    return "maskContentUnits";
                }

                return null;
            case 'p':
                if (name is [_, 'a', 't', 't', 'e', 'r', 'n', 't', 'r', 'a', 'n', 's', 'f', 'o', 'r', 'm'])
                {
                    return "patternTransform";
                }

                return null;
            case 'r':
                if (name is [_, 'e', 'q', 'u', 'i', 'r', 'e', 'd', 'f', 'e', 'a', 't', 'u', 'r', 'e', 's'])
                {
                    return "requiredFeatures";
                }

                return null;
            case 's':
                switch (name[8])
                {
                    case 'c':
                        if (name is [_, 'p', 'e', 'c', 'u', 'l', 'a', 'r', _, 'o', 'n', 's', 't', 'a', 'n', 't'])
                        {
                            return "specularConstant";
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'p', 'e', 'c', 'u', 'l', 'a', 'r', _, 'x', 'p', 'o', 'n', 'e', 'n', 't'])
                        {
                            return "specularExponent";
                        }

                        return null;
                    default:
                        return null;
                }
            case 'x':
                if (name is [_, 'c', 'h', 'a', 'n', 'n', 'e', 'l', 's', 'e', 'l', 'e', 'c', 't', 'o', 'r'])
                {
                    return "xChannelSelector";
                }

                return null;
            case 'y':
                if (name is [_, 'c', 'h', 'a', 'n', 'n', 'e', 'l', 's', 'e', 'l', 'e', 'c', 't', 'o', 'r'])
                {
                    return "yChannelSelector";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength17(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'g':
                if (name is [_, 'r', 'a', 'd', 'i', 'e', 'n', 't', 't', 'r', 'a', 'n', 's', 'f', 'o', 'r', 'm'])
                {
                    return "gradientTransform";
                }

                return null;
            case 'l':
                if (name is [_, 'i', 'm', 'i', 't', 'i', 'n', 'g', 'c', 'o', 'n', 'e', 'a', 'n', 'g', 'l', 'e'])
                {
                    return "limitingConeAngle";
                }

                return null;
            default:
                return null;
        }
    }

    private static string? FindWithLength18(ReadOnlySpan<char> name)
    {
        if (name is ['r', 'e', 'q', 'u', 'i', 'r', 'e', 'd', 'e', 'x', 't', 'e', 'n', 's', 'i', 'o', 'n', 's'])
        {
            return "requiredExtensions";
        }

        return null;
    }

    private static string? FindWithLength19(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case 'a':
                if (name is ['p', _, 't', 't', 'e', 'r', 'n', 'c', 'o', 'n', 't', 'e', 'n', 't', 'u', 'n', 'i', 't', 's'])
                {
                    return "patternContentUnits";
                }

                return null;
            case 'r':
                if (name is ['p', _, 'e', 's', 'e', 'r', 'v', 'e', 'a', 's', 'p', 'e', 'c', 't', 'r', 'a', 't', 'i', 'o'])
                {
                    return "preserveAspectRatio";
                }

                return null;
            default:
                return null;
        }
    }
}
