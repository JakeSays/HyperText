// CodeGenerator produced this file from MathMlElements.txt. Change that file and run the tool
// again.

using System;

namespace HyperText.Dom;

internal static class MathMlElementNames
{
    public static ElementName A { get; } = new(MarkupNamespace.MathMl, "a", HtmlTag.Unknown);

    public static ElementName Annotation { get; } = new(MarkupNamespace.MathMl, "annotation", HtmlTag.Unknown);

    public static ElementName AnnotationXml { get; } = new(MarkupNamespace.MathMl, "annotation-xml", HtmlTag.Unknown);

    public static ElementName Maction { get; } = new(MarkupNamespace.MathMl, "maction", HtmlTag.Unknown);

    public static ElementName Malignmark { get; } = new(MarkupNamespace.MathMl, "malignmark", HtmlTag.Unknown);

    public static ElementName Math { get; } = new(MarkupNamespace.MathMl, "math", HtmlTag.Unknown);

    public static ElementName Merror { get; } = new(MarkupNamespace.MathMl, "merror", HtmlTag.Unknown);

    public static ElementName Mfrac { get; } = new(MarkupNamespace.MathMl, "mfrac", HtmlTag.Unknown);

    public static ElementName Mglyph { get; } = new(MarkupNamespace.MathMl, "mglyph", HtmlTag.Unknown);

    public static ElementName Mi { get; } = new(MarkupNamespace.MathMl, "mi", HtmlTag.Unknown);

    public static ElementName Mmultiscripts { get; } = new(MarkupNamespace.MathMl, "mmultiscripts", HtmlTag.Unknown);

    public static ElementName Mn { get; } = new(MarkupNamespace.MathMl, "mn", HtmlTag.Unknown);

    public static ElementName Mo { get; } = new(MarkupNamespace.MathMl, "mo", HtmlTag.Unknown);

    public static ElementName Mover { get; } = new(MarkupNamespace.MathMl, "mover", HtmlTag.Unknown);

    public static ElementName Mpadded { get; } = new(MarkupNamespace.MathMl, "mpadded", HtmlTag.Unknown);

    public static ElementName Mphantom { get; } = new(MarkupNamespace.MathMl, "mphantom", HtmlTag.Unknown);

    public static ElementName Mprescripts { get; } = new(MarkupNamespace.MathMl, "mprescripts", HtmlTag.Unknown);

    public static ElementName Mroot { get; } = new(MarkupNamespace.MathMl, "mroot", HtmlTag.Unknown);

    public static ElementName Mrow { get; } = new(MarkupNamespace.MathMl, "mrow", HtmlTag.Unknown);

    public static ElementName Ms { get; } = new(MarkupNamespace.MathMl, "ms", HtmlTag.Unknown);

    public static ElementName Mspace { get; } = new(MarkupNamespace.MathMl, "mspace", HtmlTag.Unknown);

    public static ElementName Msqrt { get; } = new(MarkupNamespace.MathMl, "msqrt", HtmlTag.Unknown);

    public static ElementName Mstyle { get; } = new(MarkupNamespace.MathMl, "mstyle", HtmlTag.Unknown);

    public static ElementName Msub { get; } = new(MarkupNamespace.MathMl, "msub", HtmlTag.Unknown);

    public static ElementName Msubsup { get; } = new(MarkupNamespace.MathMl, "msubsup", HtmlTag.Unknown);

    public static ElementName Msup { get; } = new(MarkupNamespace.MathMl, "msup", HtmlTag.Unknown);

    public static ElementName Mtable { get; } = new(MarkupNamespace.MathMl, "mtable", HtmlTag.Unknown);

    public static ElementName Mtd { get; } = new(MarkupNamespace.MathMl, "mtd", HtmlTag.Unknown);

    public static ElementName Mtext { get; } = new(MarkupNamespace.MathMl, "mtext", HtmlTag.Unknown);

    public static ElementName Mtr { get; } = new(MarkupNamespace.MathMl, "mtr", HtmlTag.Unknown);

    public static ElementName Munder { get; } = new(MarkupNamespace.MathMl, "munder", HtmlTag.Unknown);

    public static ElementName Munderover { get; } = new(MarkupNamespace.MathMl, "munderover", HtmlTag.Unknown);

    public static ElementName None { get; } = new(MarkupNamespace.MathMl, "none", HtmlTag.Unknown);

    public static ElementName Semantics { get; } = new(MarkupNamespace.MathMl, "semantics", HtmlTag.Unknown);

    // The comparison is exact, so HTML text has to be in lower case already.
    public static ElementName? Find(ReadOnlySpan<char> name)
    {
        switch (name.Length)
        {
            case 1:
                return FindWithLength1(name);
            case 2:
                return FindWithLength2(name);
            case 3:
                return FindWithLength3(name);
            case 4:
                return FindWithLength4(name);
            case 5:
                return FindWithLength5(name);
            case 6:
                return FindWithLength6(name);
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
            case 13:
                return FindWithLength13(name);
            case 14:
                return FindWithLength14(name);
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength1(ReadOnlySpan<char> name)
    {
        if (name is ['a'])
        {
            return A;
        }

        return null;
    }

    private static ElementName? FindWithLength2(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case 'i':
                if (name is ['m', _])
                {
                    return Mi;
                }

                return null;
            case 'n':
                if (name is ['m', _])
                {
                    return Mn;
                }

                return null;
            case 'o':
                if (name is ['m', _])
                {
                    return Mo;
                }

                return null;
            case 's':
                if (name is ['m', _])
                {
                    return Ms;
                }

                return null;
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength3(ReadOnlySpan<char> name)
    {
        switch (name[2])
        {
            case 'd':
                if (name is ['m', 't', _])
                {
                    return Mtd;
                }

                return null;
            case 'r':
                if (name is ['m', 't', _])
                {
                    return Mtr;
                }

                return null;
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength4(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'b':
                if (name is ['m', 's', 'u', _])
                {
                    return Msub;
                }

                return null;
            case 'e':
                if (name is ['n', 'o', 'n', _])
                {
                    return None;
                }

                return null;
            case 'h':
                if (name is ['m', 'a', 't', _])
                {
                    return Math;
                }

                return null;
            case 'p':
                if (name is ['m', 's', 'u', _])
                {
                    return Msup;
                }

                return null;
            case 'w':
                if (name is ['m', 'r', 'o', _])
                {
                    return Mrow;
                }

                return null;
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength5(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case 'f':
                if (name is ['m', _, 'r', 'a', 'c'])
                {
                    return Mfrac;
                }

                return null;
            case 'o':
                if (name is ['m', _, 'v', 'e', 'r'])
                {
                    return Mover;
                }

                return null;
            case 'r':
                if (name is ['m', _, 'o', 'o', 't'])
                {
                    return Mroot;
                }

                return null;
            case 's':
                if (name is ['m', _, 'q', 'r', 't'])
                {
                    return Msqrt;
                }

                return null;
            case 't':
                if (name is ['m', _, 'e', 'x', 't'])
                {
                    return Mtext;
                }

                return null;
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength6(ReadOnlySpan<char> name)
    {
        switch (name[2])
        {
            case 'a':
                if (name is ['m', 't', _, 'b', 'l', 'e'])
                {
                    return Mtable;
                }

                return null;
            case 'l':
                if (name is ['m', 'g', _, 'y', 'p', 'h'])
                {
                    return Mglyph;
                }

                return null;
            case 'n':
                if (name is ['m', 'u', _, 'd', 'e', 'r'])
                {
                    return Munder;
                }

                return null;
            case 'p':
                if (name is ['m', 's', _, 'a', 'c', 'e'])
                {
                    return Mspace;
                }

                return null;
            case 'r':
                if (name is ['m', 'e', _, 'r', 'o', 'r'])
                {
                    return Merror;
                }

                return null;
            case 't':
                if (name is ['m', 's', _, 'y', 'l', 'e'])
                {
                    return Mstyle;
                }

                return null;
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength7(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case 'a':
                if (name is ['m', _, 'c', 't', 'i', 'o', 'n'])
                {
                    return Maction;
                }

                return null;
            case 'p':
                if (name is ['m', _, 'a', 'd', 'd', 'e', 'd'])
                {
                    return Mpadded;
                }

                return null;
            case 's':
                if (name is ['m', _, 'u', 'b', 's', 'u', 'p'])
                {
                    return Msubsup;
                }

                return null;
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength8(ReadOnlySpan<char> name)
    {
        if (name is ['m', 'p', 'h', 'a', 'n', 't', 'o', 'm'])
        {
            return Mphantom;
        }

        return null;
    }

    private static ElementName? FindWithLength9(ReadOnlySpan<char> name)
    {
        if (name is ['s', 'e', 'm', 'a', 'n', 't', 'i', 'c', 's'])
        {
            return Semantics;
        }

        return null;
    }

    private static ElementName? FindWithLength10(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case 'a':
                if (name is ['m', _, 'l', 'i', 'g', 'n', 'm', 'a', 'r', 'k'])
                {
                    return Malignmark;
                }

                return null;
            case 'n':
                if (name is ['a', _, 'n', 'o', 't', 'a', 't', 'i', 'o', 'n'])
                {
                    return Annotation;
                }

                return null;
            case 'u':
                if (name is ['m', _, 'n', 'd', 'e', 'r', 'o', 'v', 'e', 'r'])
                {
                    return Munderover;
                }

                return null;
            default:
                return null;
        }
    }

    private static ElementName? FindWithLength11(ReadOnlySpan<char> name)
    {
        if (name is ['m', 'p', 'r', 'e', 's', 'c', 'r', 'i', 'p', 't', 's'])
        {
            return Mprescripts;
        }

        return null;
    }

    private static ElementName? FindWithLength13(ReadOnlySpan<char> name)
    {
        if (name is ['m', 'm', 'u', 'l', 't', 'i', 's', 'c', 'r', 'i', 'p', 't', 's'])
        {
            return Mmultiscripts;
        }

        return null;
    }

    private static ElementName? FindWithLength14(ReadOnlySpan<char> name)
    {
        if (name is ['a', 'n', 'n', 'o', 't', 'a', 't', 'i', 'o', 'n', '-', 'x', 'm', 'l'])
        {
            return AnnotationXml;
        }

        return null;
    }
}
