// CodeGenerator produced this file from NamedColors.txt. Change that file and run the tool again.

using System;

namespace HyperText.Parsing;

internal static class NamedColors
{
    public const int MaximumNameLength = 20;

    // The comparison is exact, so HTML text has to be in lower case already.
    public static RgbColor? Find(ReadOnlySpan<char> name)
    {
        switch (name.Length)
        {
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
            case 20:
                return FindWithLength20(name);
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength3(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'r':
                if (name is [_, 'e', 'd'])
                {
                    return new RgbColor(0xFF, 0x00, 0x00);
                }

                return null;
            case 't':
                if (name is [_, 'a', 'n'])
                {
                    return new RgbColor(0xD2, 0xB4, 0x8C);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength4(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'a':
                if (name is ['a', 'q', 'u', _])
                {
                    return new RgbColor(0x00, 0xFF, 0xFF);
                }

                return null;
            case 'd':
                if (name is ['g', 'o', 'l', _])
                {
                    return new RgbColor(0xFF, 0xD7, 0x00);
                }

                return null;
            case 'e':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'l', 'u', _])
                        {
                            return new RgbColor(0x00, 0x00, 0xFF);
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'm', _])
                        {
                            return new RgbColor(0x00, 0xFF, 0x00);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                if (name is ['p', 'i', 'n', _])
                {
                    return new RgbColor(0xFF, 0xC0, 0xCB);
                }

                return null;
            case 'l':
                if (name is ['t', 'e', 'a', _])
                {
                    return new RgbColor(0x00, 0x80, 0x80);
                }

                return null;
            case 'm':
                if (name is ['p', 'l', 'u', _])
                {
                    return new RgbColor(0xDD, 0xA0, 0xDD);
                }

                return null;
            case 'n':
                if (name is ['c', 'y', 'a', _])
                {
                    return new RgbColor(0x00, 0xFF, 0xFF);
                }

                return null;
            case 'u':
                if (name is ['p', 'e', 'r', _])
                {
                    return new RgbColor(0xCD, 0x85, 0x3F);
                }

                return null;
            case 'w':
                if (name is ['s', 'n', 'o', _])
                {
                    return new RgbColor(0xFF, 0xFA, 0xFA);
                }

                return null;
            case 'y':
                switch (name[2])
                {
                    case 'a':
                        if (name is ['g', 'r', _, _])
                        {
                            return new RgbColor(0x80, 0x80, 0x80);
                        }

                        return null;
                    case 'e':
                        if (name is ['g', 'r', _, _])
                        {
                            return new RgbColor(0x80, 0x80, 0x80);
                        }

                        return null;
                    case 'v':
                        if (name is ['n', 'a', _, _])
                        {
                            return new RgbColor(0x00, 0x00, 0x80);
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength5(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                if (name is [_, 'z', 'u', 'r', 'e'])
                {
                    return new RgbColor(0xF0, 0xFF, 0xFF);
                }

                return null;
            case 'b':
                switch (name[1])
                {
                    case 'e':
                        if (name is [_, _, 'i', 'g', 'e'])
                        {
                            return new RgbColor(0xF5, 0xF5, 0xDC);
                        }

                        return null;
                    case 'l':
                        if (name is [_, _, 'a', 'c', 'k'])
                        {
                            return new RgbColor(0x00, 0x00, 0x00);
                        }

                        return null;
                    case 'r':
                        if (name is [_, _, 'o', 'w', 'n'])
                        {
                            return new RgbColor(0xA5, 0x2A, 0x2A);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'c':
                if (name is [_, 'o', 'r', 'a', 'l'])
                {
                    return new RgbColor(0xFF, 0x7F, 0x50);
                }

                return null;
            case 'g':
                if (name is [_, 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x00, 0x80, 0x00);
                }

                return null;
            case 'i':
                if (name is [_, 'v', 'o', 'r', 'y'])
                {
                    return new RgbColor(0xFF, 0xFF, 0xF0);
                }

                return null;
            case 'k':
                if (name is [_, 'h', 'a', 'k', 'i'])
                {
                    return new RgbColor(0xF0, 0xE6, 0x8C);
                }

                return null;
            case 'l':
                if (name is [_, 'i', 'n', 'e', 'n'])
                {
                    return new RgbColor(0xFA, 0xF0, 0xE6);
                }

                return null;
            case 'o':
                if (name is [_, 'l', 'i', 'v', 'e'])
                {
                    return new RgbColor(0x80, 0x80, 0x00);
                }

                return null;
            case 'w':
                switch (name[2])
                {
                    case 'e':
                        if (name is [_, 'h', _, 'a', 't'])
                        {
                            return new RgbColor(0xF5, 0xDE, 0xB3);
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'h', _, 't', 'e'])
                        {
                            return new RgbColor(0xFF, 0xFF, 0xFF);
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength6(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'a':
                if (name is ['t', 'o', 'm', _, 't', 'o'])
                {
                    return new RgbColor(0xFF, 0x63, 0x47);
                }

                return null;
            case 'h':
                if (name is ['o', 'r', 'c', _, 'i', 'd'])
                {
                    return new RgbColor(0xDA, 0x70, 0xD6);
                }

                return null;
            case 'i':
                if (name is ['i', 'n', 'd', _, 'g', 'o'])
                {
                    return new RgbColor(0x4B, 0x00, 0x82);
                }

                return null;
            case 'l':
                switch (name[0])
                {
                    case 'v':
                        if (name is [_, 'i', 'o', _, 'e', 't'])
                        {
                            return new RgbColor(0xEE, 0x82, 0xEE);
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'e', 'l', _, 'o', 'w'])
                        {
                            return new RgbColor(0xFF, 0xFF, 0x00);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'm':
                if (name is ['s', 'a', 'l', _, 'o', 'n'])
                {
                    return new RgbColor(0xFA, 0x80, 0x72);
                }

                return null;
            case 'n':
                switch (name[0])
                {
                    case 'o':
                        if (name is [_, 'r', 'a', _, 'g', 'e'])
                        {
                            return new RgbColor(0xFF, 0xA5, 0x00);
                        }

                        return null;
                    case 's':
                        if (name is [_, 'i', 'e', _, 'n', 'a'])
                        {
                            return new RgbColor(0xA0, 0x52, 0x2D);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['m', 'a', 'r', _, 'o', 'n'])
                {
                    return new RgbColor(0x80, 0x00, 0x00);
                }

                return null;
            case 'p':
                if (name is ['p', 'u', 'r', _, 'l', 'e'])
                {
                    return new RgbColor(0x80, 0x00, 0x80);
                }

                return null;
            case 'q':
                if (name is ['b', 'i', 's', _, 'u', 'e'])
                {
                    return new RgbColor(0xFF, 0xE4, 0xC4);
                }

                return null;
            case 'v':
                if (name is ['s', 'i', 'l', _, 'e', 'r'])
                {
                    return new RgbColor(0xC0, 0xC0, 0xC0);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength7(ReadOnlySpan<char> name)
    {
        switch (name[3])
        {
            case 'b':
                if (name is ['s', 'k', 'y', _, 'l', 'u', 'e'])
                {
                    return new RgbColor(0x87, 0xCE, 0xEB);
                }

                return null;
            case 'e':
                if (name is ['m', 'a', 'g', _, 'n', 't', 'a'])
                {
                    return new RgbColor(0xFF, 0x00, 0xFF);
                }

                return null;
            case 'g':
                switch (name[5])
                {
                    case 'a':
                        if (name is ['d', 'i', 'm', _, 'r', _, 'y'])
                        {
                            return new RgbColor(0x69, 0x69, 0x69);
                        }

                        return null;
                    case 'e':
                        if (name is ['d', 'i', 'm', _, 'r', _, 'y'])
                        {
                            return new RgbColor(0x69, 0x69, 0x69);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is ['f', 'u', 'c', _, 's', 'i', 'a'])
                {
                    return new RgbColor(0xFF, 0x00, 0xFF);
                }

                return null;
            case 'k':
                if (name is ['d', 'a', 'r', _, 'r', 'e', 'd'])
                {
                    return new RgbColor(0x8B, 0x00, 0x00);
                }

                return null;
            case 'l':
                if (name is ['o', 'l', 'd', _, 'a', 'c', 'e'])
                {
                    return new RgbColor(0xFD, 0xF5, 0xE6);
                }

                return null;
            case 'm':
                if (name is ['c', 'r', 'i', _, 's', 'o', 'n'])
                {
                    return new RgbColor(0xDC, 0x14, 0x3C);
                }

                return null;
            case 'p':
                if (name is ['h', 'o', 't', _, 'i', 'n', 'k'])
                {
                    return new RgbColor(0xFF, 0x69, 0xB4);
                }

                return null;
            case 's':
                if (name is ['t', 'h', 'i', _, 't', 'l', 'e'])
                {
                    return new RgbColor(0xD8, 0xBF, 0xD8);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength8(ReadOnlySpan<char> name)
    {
        switch (name[4])
        {
            case 'a':
                if (name is ['m', 'o', 'c', 'c', _, 's', 'i', 'n'])
                {
                    return new RgbColor(0xFF, 0xE4, 0xB5);
                }

                return null;
            case 'b':
                if (name is ['d', 'a', 'r', 'k', _, 'l', 'u', 'e'])
                {
                    return new RgbColor(0x00, 0x00, 0x8B);
                }

                return null;
            case 'c':
                if (name is ['d', 'a', 'r', 'k', _, 'y', 'a', 'n'])
                {
                    return new RgbColor(0x00, 0x8B, 0x8B);
                }

                return null;
            case 'g':
                switch (name[6])
                {
                    case 'a':
                        if (name is ['d', 'a', 'r', 'k', _, 'r', _, 'y'])
                        {
                            return new RgbColor(0xA9, 0xA9, 0xA9);
                        }

                        return null;
                    case 'e':
                        if (name is ['d', 'a', 'r', 'k', _, 'r', _, 'y'])
                        {
                            return new RgbColor(0xA9, 0xA9, 0xA9);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'h':
                if (name is ['s', 'e', 'a', 's', _, 'e', 'l', 'l'])
                {
                    return new RgbColor(0xFF, 0xF5, 0xEE);
                }

                return null;
            case 'n':
                if (name is ['l', 'a', 'v', 'e', _, 'd', 'e', 'r'])
                {
                    return new RgbColor(0xE6, 0xE6, 0xFA);
                }

                return null;
            case 'p':
                if (name is ['d', 'e', 'e', 'p', _, 'i', 'n', 'k'])
                {
                    return new RgbColor(0xFF, 0x14, 0x93);
                }

                return null;
            case 'r':
                if (name is ['s', 'e', 'a', 'g', _, 'e', 'e', 'n'])
                {
                    return new RgbColor(0x2E, 0x8B, 0x57);
                }

                return null;
            case 's':
                if (name is ['c', 'o', 'r', 'n', _, 'i', 'l', 'k'])
                {
                    return new RgbColor(0xFF, 0xF8, 0xDC);
                }

                return null;
            case 'y':
                if (name is ['h', 'o', 'n', 'e', _, 'd', 'e', 'w'])
                {
                    return new RgbColor(0xF0, 0xFF, 0xF0);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength9(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'a':
                if (name is [_, 'l', 'i', 'c', 'e', 'b', 'l', 'u', 'e'])
                {
                    return new RgbColor(0xF0, 0xF8, 0xFF);
                }

                return null;
            case 'b':
                if (name is [_, 'u', 'r', 'l', 'y', 'w', 'o', 'o', 'd'])
                {
                    return new RgbColor(0xDE, 0xB8, 0x87);
                }

                return null;
            case 'c':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'd', 'e', 't', 'b', 'l', 'u', 'e'])
                        {
                            return new RgbColor(0x5F, 0x9E, 0xA0);
                        }

                        return null;
                    case 'h':
                        if (name is [_, _, 'o', 'c', 'o', 'l', 'a', 't', 'e'])
                        {
                            return new RgbColor(0xD2, 0x69, 0x1E);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'd':
                switch (name[4])
                {
                    case 'g':
                        if (name is [_, 'a', 'r', 'k', _, 'r', 'e', 'e', 'n'])
                        {
                            return new RgbColor(0x00, 0x64, 0x00);
                        }

                        return null;
                    case 'k':
                        if (name is [_, 'a', 'r', 'k', _, 'h', 'a', 'k', 'i'])
                        {
                            return new RgbColor(0xBD, 0xB7, 0x6B);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is [_, 'i', 'r', 'e', 'b', 'r', 'i', 'c', 'k'])
                {
                    return new RgbColor(0xB2, 0x22, 0x22);
                }

                return null;
            case 'g':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'i', 'n', 's', 'b', 'o', 'r', 'o'])
                        {
                            return new RgbColor(0xDC, 0xDC, 0xDC);
                        }

                        return null;
                    case 'o':
                        if (name is [_, _, 'l', 'd', 'e', 'n', 'r', 'o', 'd'])
                        {
                            return new RgbColor(0xDA, 0xA5, 0x20);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                if (name is [_, 'n', 'd', 'i', 'a', 'n', 'r', 'e', 'd'])
                {
                    return new RgbColor(0xCD, 0x5C, 0x5C);
                }

                return null;
            case 'l':
                switch (name[5])
                {
                    case 'b':
                        if (name is [_, 'i', 'g', 'h', 't', _, 'l', 'u', 'e'])
                        {
                            return new RgbColor(0xAD, 0xD8, 0xE6);
                        }

                        return null;
                    case 'c':
                        if (name is [_, 'i', 'g', 'h', 't', _, 'y', 'a', 'n'])
                        {
                            return new RgbColor(0xE0, 0xFF, 0xFF);
                        }

                        return null;
                    case 'g':
                        switch (name[7])
                        {
                            case 'a':
                                if (name is [_, 'i', 'g', 'h', 't', _, 'r', _, 'y'])
                                {
                                    return new RgbColor(0xD3, 0xD3, 0xD3);
                                }

                                return null;
                            case 'e':
                                if (name is [_, 'i', 'g', 'h', 't', _, 'r', _, 'y'])
                                {
                                    return new RgbColor(0xD3, 0xD3, 0xD3);
                                }

                                return null;
                            default:
                                return null;
                        }
                    case 'p':
                        if (name is [_, 'i', 'g', 'h', 't', _, 'i', 'n', 'k'])
                        {
                            return new RgbColor(0xFF, 0xB6, 0xC1);
                        }

                        return null;
                    case 'r':
                        switch (name[1])
                        {
                            case 'a':
                                if (name is [_, _, 'w', 'n', 'g', _, 'e', 'e', 'n'])
                                {
                                    return new RgbColor(0x7C, 0xFC, 0x00);
                                }

                                return null;
                            case 'i':
                                if (name is [_, _, 'm', 'e', 'g', _, 'e', 'e', 'n'])
                                {
                                    return new RgbColor(0x32, 0xCD, 0x32);
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 'm':
                switch (name[2])
                {
                    case 'n':
                        if (name is [_, 'i', _, 't', 'c', 'r', 'e', 'a', 'm'])
                        {
                            return new RgbColor(0xF5, 0xFF, 0xFA);
                        }

                        return null;
                    case 's':
                        if (name is [_, 'i', _, 't', 'y', 'r', 'o', 's', 'e'])
                        {
                            return new RgbColor(0xFF, 0xE4, 0xE1);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[1])
                {
                    case 'l':
                        if (name is [_, _, 'i', 'v', 'e', 'd', 'r', 'a', 'b'])
                        {
                            return new RgbColor(0x6B, 0x8E, 0x23);
                        }

                        return null;
                    case 'r':
                        if (name is [_, _, 'a', 'n', 'g', 'e', 'r', 'e', 'd'])
                        {
                            return new RgbColor(0xFF, 0x45, 0x00);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[1])
                {
                    case 'a':
                        if (name is [_, _, 'l', 'e', 'g', 'r', 'e', 'e', 'n'])
                        {
                            return new RgbColor(0x98, 0xFB, 0x98);
                        }

                        return null;
                    case 'e':
                        if (name is [_, _, 'a', 'c', 'h', 'p', 'u', 'f', 'f'])
                        {
                            return new RgbColor(0xFF, 0xDA, 0xB9);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[2])
                {
                    case 's':
                        if (name is [_, 'o', _, 'y', 'b', 'r', 'o', 'w', 'n'])
                        {
                            return new RgbColor(0xBC, 0x8F, 0x8F);
                        }

                        return null;
                    case 'y':
                        if (name is [_, 'o', _, 'a', 'l', 'b', 'l', 'u', 'e'])
                        {
                            return new RgbColor(0x41, 0x69, 0xE1);
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[7])
                {
                    case 'a':
                        if (name is [_, 'l', 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return new RgbColor(0x70, 0x80, 0x90);
                        }

                        return null;
                    case 'e':
                        if (name is [_, 'l', 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return new RgbColor(0x70, 0x80, 0x90);
                        }

                        return null;
                    case 'u':
                        switch (name[1])
                        {
                            case 'l':
                                if (name is [_, _, 'a', 't', 'e', 'b', 'l', _, 'e'])
                                {
                                    return new RgbColor(0x6A, 0x5A, 0xCD);
                                }

                                return null;
                            case 't':
                                if (name is [_, _, 'e', 'e', 'l', 'b', 'l', _, 'e'])
                                {
                                    return new RgbColor(0x46, 0x82, 0xB4);
                                }

                                return null;
                            default:
                                return null;
                        }
                    default:
                        return null;
                }
            case 't':
                if (name is [_, 'u', 'r', 'q', 'u', 'o', 'i', 's', 'e'])
                {
                    return new RgbColor(0x40, 0xE0, 0xD0);
                }

                return null;
            case 'v':
                if (name is [_, 'i', 'o', 'l', 'e', 't', 'r', 'e', 'd'])
                {
                    return new RgbColor(0xD0, 0x20, 0x90);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength10(ReadOnlySpan<char> name)
    {
        switch (name[8])
        {
            case 'a':
                if (name is ['l', 'i', 'g', 'h', 't', 'c', 'o', 'r', _, 'l'])
                {
                    return new RgbColor(0xF0, 0x80, 0x80);
                }

                return null;
            case 'e':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'l', 'u', 'e', 'v', 'i', 'o', 'l', _, 't'])
                        {
                            return new RgbColor(0x8A, 0x2B, 0xE2);
                        }

                        return null;
                    case 'd':
                        if (name is [_, 'a', 'r', 'k', 'v', 'i', 'o', 'l', _, 't'])
                        {
                            return new RgbColor(0x94, 0x00, 0xD3);
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', 'h', 't', 'g', 'r', 'e', _, 'n'])
                        {
                            return new RgbColor(0x90, 0xEE, 0x90);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'g':
                if (name is ['d', 'a', 'r', 'k', 'o', 'r', 'a', 'n', _, 'e'])
                {
                    return new RgbColor(0xFF, 0x8C, 0x00);
                }

                return null;
            case 'i':
                switch (name[0])
                {
                    case 'd':
                        if (name is [_, 'a', 'r', 'k', 'o', 'r', 'c', 'h', _, 'd'])
                        {
                            return new RgbColor(0x99, 0x32, 0xCC);
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'p', 'a', 'y', 'a', 'w', 'h', _, 'p'])
                        {
                            return new RgbColor(0xFF, 0xEF, 0xD5);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                if (name is ['w', 'h', 'i', 't', 'e', 's', 'm', 'o', _, 'e'])
                {
                    return new RgbColor(0xF5, 0xF5, 0xF5);
                }

                return null;
            case 'n':
                if (name is ['a', 'q', 'u', 'a', 'm', 'a', 'r', 'i', _, 'e'])
                {
                    return new RgbColor(0x7F, 0xFF, 0xD4);
                }

                return null;
            case 'o':
                if (name is ['d', 'a', 'r', 'k', 's', 'a', 'l', 'm', _, 'n'])
                {
                    return new RgbColor(0xE9, 0x96, 0x7A);
                }

                return null;
            case 's':
                if (name is ['c', 'h', 'a', 'r', 't', 'r', 'e', 'u', _, 'e'])
                {
                    return new RgbColor(0x7F, 0xFF, 0x00);
                }

                return null;
            case 't':
                if (name is ['g', 'h', 'o', 's', 't', 'w', 'h', 'i', _, 'e'])
                {
                    return new RgbColor(0xF8, 0xF8, 0xFF);
                }

                return null;
            case 'u':
                switch (name[0])
                {
                    case 'd':
                        if (name is [_, 'o', 'd', 'g', 'e', 'r', 'b', 'l', _, 'e'])
                        {
                            return new RgbColor(0x1E, 0x90, 0xFF);
                        }

                        return null;
                    case 'm':
                        if (name is [_, 'e', 'd', 'i', 'u', 'm', 'b', 'l', _, 'e'])
                        {
                            return new RgbColor(0x00, 0x00, 0xCD);
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'o', 'w', 'd', 'e', 'r', 'b', 'l', _, 'e'])
                        {
                            return new RgbColor(0xB0, 0xE0, 0xE6);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'w':
                if (name is ['s', 'a', 'n', 'd', 'y', 'b', 'r', 'o', _, 'n'])
                {
                    return new RgbColor(0xF4, 0xA4, 0x60);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength11(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case 'a':
                if (name is ['d', 'a', 'r', 'k', 'm', _, 'g', 'e', 'n', 't', 'a'])
                {
                    return new RgbColor(0x8B, 0x00, 0x8B);
                }

                return null;
            case 'e':
                if (name is ['s', 'a', 'd', 'd', 'l', _, 'b', 'r', 'o', 'w', 'n'])
                {
                    return new RgbColor(0x8B, 0x45, 0x13);
                }

                return null;
            case 'g':
                if (name is ['s', 'p', 'r', 'i', 'n', _, 'g', 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x00, 0xFF, 0x7F);
                }

                return null;
            case 'k':
                if (name is ['d', 'e', 'e', 'p', 's', _, 'y', 'b', 'l', 'u', 'e'])
                {
                    return new RgbColor(0x00, 0xBF, 0xFF);
                }

                return null;
            case 'l':
                if (name is ['f', 'l', 'o', 'r', 'a', _, 'w', 'h', 'i', 't', 'e'])
                {
                    return new RgbColor(0xFF, 0xFA, 0xF0);
                }

                return null;
            case 'o':
                if (name is ['n', 'a', 'v', 'a', 'j', _, 'w', 'h', 'i', 't', 'e'])
                {
                    return new RgbColor(0xFF, 0xDE, 0xAD);
                }

                return null;
            case 's':
                if (name is ['l', 'i', 'g', 'h', 't', _, 'a', 'l', 'm', 'o', 'n'])
                {
                    return new RgbColor(0xFF, 0xA0, 0x7A);
                }

                return null;
            case 't':
                if (name is ['f', 'o', 'r', 'e', 's', _, 'g', 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x22, 0x8B, 0x22);
                }

                return null;
            case 'w':
                if (name is ['y', 'e', 'l', 'l', 'o', _, 'g', 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x9A, 0xCD, 0x32);
                }

                return null;
            case 'y':
                switch (name[0])
                {
                    case 'g':
                        if (name is [_, 'r', 'e', 'e', 'n', _, 'e', 'l', 'l', 'o', 'w'])
                        {
                            return new RgbColor(0xAD, 0xFF, 0x2F);
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'i', 'g', 'h', 't', _, 'e', 'l', 'l', 'o', 'w'])
                        {
                            return new RgbColor(0xFF, 0xFF, 0xE0);
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength12(ReadOnlySpan<char> name)
    {
        switch (name[7])
        {
            case 'g':
                if (name is ['d', 'a', 'r', 'k', 's', 'e', 'a', _, 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x8F, 0xBC, 0x8F);
                }

                return null;
            case 'i':
                if (name is ['l', 'e', 'm', 'o', 'n', 'c', 'h', _, 'f', 'f', 'o', 'n'])
                {
                    return new RgbColor(0xFF, 0xFA, 0xCD);
                }

                return null;
            case 'r':
                if (name is ['m', 'e', 'd', 'i', 'u', 'm', 'o', _, 'c', 'h', 'i', 'd'])
                {
                    return new RgbColor(0xBA, 0x55, 0xD3);
                }

                return null;
            case 't':
                if (name is ['m', 'i', 'd', 'n', 'i', 'g', 'h', _, 'b', 'l', 'u', 'e'])
                {
                    return new RgbColor(0x19, 0x19, 0x70);
                }

                return null;
            case 'u':
                if (name is ['m', 'e', 'd', 'i', 'u', 'm', 'p', _, 'r', 'p', 'l', 'e'])
                {
                    return new RgbColor(0x93, 0x70, 0xDB);
                }

                return null;
            case 'w':
                if (name is ['a', 'n', 't', 'i', 'q', 'u', 'e', _, 'h', 'i', 't', 'e'])
                {
                    return new RgbColor(0xFA, 0xEB, 0xD7);
                }

                return null;
            case 'y':
                if (name is ['l', 'i', 'g', 'h', 't', 's', 'k', _, 'b', 'l', 'u', 'e'])
                {
                    return new RgbColor(0x87, 0xCE, 0xFA);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength13(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case 'c':
                if (name is ['r', 'e', 'b', 'e', 'c', _, 'a', 'p', 'u', 'r', 'p', 'l', 'e'])
                {
                    return new RgbColor(0x66, 0x33, 0x99);
                }

                return null;
            case 'd':
                if (name is ['l', 'a', 'v', 'e', 'n', _, 'e', 'r', 'b', 'l', 'u', 's', 'h'])
                {
                    return new RgbColor(0xFF, 0xF0, 0xF5);
                }

                return null;
            case 'i':
                if (name is ['p', 'a', 'l', 'e', 'v', _, 'o', 'l', 'e', 't', 'r', 'e', 'd'])
                {
                    return new RgbColor(0xDB, 0x70, 0x93);
                }

                return null;
            case 'l':
                switch (name[11])
                {
                    case 'a':
                        if (name is ['d', 'a', 'r', 'k', 's', _, 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return new RgbColor(0x2F, 0x4F, 0x4F);
                        }

                        return null;
                    case 'e':
                        if (name is ['d', 'a', 'r', 'k', 's', _, 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return new RgbColor(0x2F, 0x4F, 0x4F);
                        }

                        return null;
                    case 'u':
                        if (name is ['d', 'a', 'r', 'k', 's', _, 'a', 't', 'e', 'b', 'l', _, 'e'])
                        {
                            return new RgbColor(0x48, 0x3D, 0x8B);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                switch (name[0])
                {
                    case 'd':
                        if (name is [_, 'a', 'r', 'k', 'g', _, 'l', 'd', 'e', 'n', 'r', 'o', 'd'])
                        {
                            return new RgbColor(0xB8, 0x86, 0x0B);
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'l', 'e', 'g', _, 'l', 'd', 'e', 'n', 'r', 'o', 'd'])
                        {
                            return new RgbColor(0xEE, 0xE8, 0xAA);
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['l', 'i', 'g', 'h', 't', _, 'e', 'a', 'g', 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x20, 0xB2, 0xAA);
                }

                return null;
            case 'u':
                switch (name[0])
                {
                    case 'd':
                        if (name is [_, 'a', 'r', 'k', 't', _, 'r', 'q', 'u', 'o', 'i', 's', 'e'])
                        {
                            return new RgbColor(0x00, 0xCE, 0xD1);
                        }

                        return null;
                    case 'p':
                        if (name is [_, 'a', 'l', 'e', 't', _, 'r', 'q', 'u', 'o', 'i', 's', 'e'])
                        {
                            return new RgbColor(0xAF, 0xEE, 0xEE);
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength14(ReadOnlySpan<char> name)
    {
        switch (name[6])
        {
            case 'e':
                if (name is ['b', 'l', 'a', 'n', 'c', 'h', _, 'd', 'a', 'l', 'm', 'o', 'n', 'd'])
                {
                    return new RgbColor(0xFF, 0xEB, 0xCD);
                }

                return null;
            case 'i':
                if (name is ['d', 'a', 'r', 'k', 'o', 'l', _, 'v', 'e', 'g', 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x55, 0x6B, 0x2F);
                }

                return null;
            case 'l':
                switch (name[12])
                {
                    case 'a':
                        if (name is ['l', 'i', 'g', 'h', 't', 's', _, 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return new RgbColor(0x77, 0x88, 0x99);
                        }

                        return null;
                    case 'e':
                        if (name is ['l', 'i', 'g', 'h', 't', 's', _, 'a', 't', 'e', 'g', 'r', _, 'y'])
                        {
                            return new RgbColor(0x77, 0x88, 0x99);
                        }

                        return null;
                    case 'u':
                        if (name is ['l', 'i', 'g', 'h', 't', 's', _, 'a', 't', 'e', 'b', 'l', _, 'e'])
                        {
                            return new RgbColor(0x84, 0x70, 0xFF);
                        }

                        return null;
                    default:
                        return null;
                }
            case 'o':
                if (name is ['c', 'o', 'r', 'n', 'f', 'l', _, 'w', 'e', 'r', 'b', 'l', 'u', 'e'])
                {
                    return new RgbColor(0x64, 0x95, 0xED);
                }

                return null;
            case 's':
                if (name is ['m', 'e', 'd', 'i', 'u', 'm', _, 'e', 'a', 'g', 'r', 'e', 'e', 'n'])
                {
                    return new RgbColor(0x3C, 0xB3, 0x71);
                }

                return null;
            case 't':
                if (name is ['l', 'i', 'g', 'h', 't', 's', _, 'e', 'e', 'l', 'b', 'l', 'u', 'e'])
                {
                    return new RgbColor(0xB0, 0xC4, 0xDE);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength15(ReadOnlySpan<char> name)
    {
        switch (name[6])
        {
            case 's':
                if (name is ['m', 'e', 'd', 'i', 'u', 'm', _, 'l', 'a', 't', 'e', 'b', 'l', 'u', 'e'])
                {
                    return new RgbColor(0x7B, 0x68, 0xEE);
                }

                return null;
            case 't':
                if (name is ['m', 'e', 'd', 'i', 'u', 'm', _, 'u', 'r', 'q', 'u', 'o', 'i', 's', 'e'])
                {
                    return new RgbColor(0x48, 0xD1, 0xCC);
                }

                return null;
            case 'v':
                if (name is ['m', 'e', 'd', 'i', 'u', 'm', _, 'i', 'o', 'l', 'e', 't', 'r', 'e', 'd'])
                {
                    return new RgbColor(0xC7, 0x15, 0x85);
                }

                return null;
            default:
                return null;
        }
    }

    private static RgbColor? FindWithLength16(ReadOnlySpan<char> name)
    {
        if (name is ['m', 'e', 'd', 'i', 'u', 'm', 'a', 'q', 'u', 'a', 'm', 'a', 'r', 'i', 'n', 'e'])
        {
            return new RgbColor(0x66, 0xCD, 0xAA);
        }

        return null;
    }

    private static RgbColor? FindWithLength17(ReadOnlySpan<char> name)
    {
        if (name is ['m', 'e', 'd', 'i', 'u', 'm', 's', 'p', 'r', 'i', 'n', 'g', 'g', 'r', 'e', 'e', 'n'])
        {
            return new RgbColor(0x00, 0xFA, 0x9A);
        }

        return null;
    }

    private static RgbColor? FindWithLength20(ReadOnlySpan<char> name)
    {
        if (name is ['l', 'i', 'g', 'h', 't', 'g', 'o', 'l', 'd', 'e', 'n', 'r', 'o', 'd', 'y', 'e', 'l', 'l', 'o', 'w'])
        {
            return new RgbColor(0xFA, 0xFA, 0xD2);
        }

        return null;
    }
}
