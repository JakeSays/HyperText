// CodeGenerator produced this file from EncodingLabels.txt. Change that file and run the tool
// again.

using System;

namespace HyperText.Parsing;

internal static class EncodingLabels
{
    public static string GetName(CharacterEncoding encoding)
    {
        switch (encoding)
        {
            case CharacterEncoding.Utf8:
                return "UTF-8";
            case CharacterEncoding.Ibm866:
                return "IBM866";
            case CharacterEncoding.Iso88592:
                return "ISO-8859-2";
            case CharacterEncoding.Iso88593:
                return "ISO-8859-3";
            case CharacterEncoding.Iso88594:
                return "ISO-8859-4";
            case CharacterEncoding.Iso88595:
                return "ISO-8859-5";
            case CharacterEncoding.Iso88596:
                return "ISO-8859-6";
            case CharacterEncoding.Iso88597:
                return "ISO-8859-7";
            case CharacterEncoding.Iso88598:
                return "ISO-8859-8";
            case CharacterEncoding.Iso88598I:
                return "ISO-8859-8-I";
            case CharacterEncoding.Iso885910:
                return "ISO-8859-10";
            case CharacterEncoding.Iso885913:
                return "ISO-8859-13";
            case CharacterEncoding.Iso885914:
                return "ISO-8859-14";
            case CharacterEncoding.Iso885915:
                return "ISO-8859-15";
            case CharacterEncoding.Iso885916:
                return "ISO-8859-16";
            case CharacterEncoding.Koi8R:
                return "KOI8-R";
            case CharacterEncoding.Koi8U:
                return "KOI8-U";
            case CharacterEncoding.Macintosh:
                return "macintosh";
            case CharacterEncoding.Windows874:
                return "windows-874";
            case CharacterEncoding.Windows1250:
                return "windows-1250";
            case CharacterEncoding.Windows1251:
                return "windows-1251";
            case CharacterEncoding.Windows1252:
                return "windows-1252";
            case CharacterEncoding.Windows1253:
                return "windows-1253";
            case CharacterEncoding.Windows1254:
                return "windows-1254";
            case CharacterEncoding.Windows1255:
                return "windows-1255";
            case CharacterEncoding.Windows1256:
                return "windows-1256";
            case CharacterEncoding.Windows1257:
                return "windows-1257";
            case CharacterEncoding.Windows1258:
                return "windows-1258";
            case CharacterEncoding.XMacCyrillic:
                return "x-mac-cyrillic";
            case CharacterEncoding.Gbk:
                return "GBK";
            case CharacterEncoding.Gb18030:
                return "gb18030";
            case CharacterEncoding.Big5:
                return "Big5";
            case CharacterEncoding.EucJp:
                return "EUC-JP";
            case CharacterEncoding.Iso2022Jp:
                return "ISO-2022-JP";
            case CharacterEncoding.ShiftJis:
                return "Shift_JIS";
            case CharacterEncoding.EucKr:
                return "EUC-KR";
            case CharacterEncoding.Replacement:
                return "replacement";
            case CharacterEncoding.Utf16BigEndian:
                return "UTF-16BE";
            case CharacterEncoding.Utf16LittleEndian:
                return "UTF-16LE";
            case CharacterEncoding.XUserDefined:
                return "x-user-defined";
            default:
                throw new ArgumentOutOfRangeException(nameof(encoding), encoding, "The value is not an encoding.");
        }
    }

    // The comparison is exact, so HTML text has to be in lower case already.
    public static CharacterEncoding? Find(ReadOnlySpan<char> name)
    {
        switch (name.Length)
        {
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

    private static CharacterEncoding? FindWithLength2(ReadOnlySpan<char> name)
    {
        switch (name[1])
        {
            case '1':
                if (name is ['l', _])
                {
                    return CharacterEncoding.Windows1252;
                }

                return null;
            case '2':
                if (name is ['l', _])
                {
                    return CharacterEncoding.Iso88592;
                }

                return null;
            case '3':
                if (name is ['l', _])
                {
                    return CharacterEncoding.Iso88593;
                }

                return null;
            case '4':
                if (name is ['l', _])
                {
                    return CharacterEncoding.Iso88594;
                }

                return null;
            case '5':
                if (name is ['l', _])
                {
                    return CharacterEncoding.Windows1254;
                }

                return null;
            case '6':
                if (name is ['l', _])
                {
                    return CharacterEncoding.Iso885910;
                }

                return null;
            case '9':
                if (name is ['l', _])
                {
                    return CharacterEncoding.Iso885915;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength3(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case '8':
                if (name is [_, '6', '6'])
                {
                    return CharacterEncoding.Ibm866;
                }

                return null;
            case 'g':
                if (name is [_, 'b', 'k'])
                {
                    return CharacterEncoding.Gbk;
                }

                return null;
            case 'k':
                if (name is [_, 'o', 'i'])
                {
                    return CharacterEncoding.Koi8R;
                }

                return null;
            case 'm':
                if (name is [_, 'a', 'c'])
                {
                    return CharacterEncoding.Macintosh;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength4(ReadOnlySpan<char> name)
    {
        switch (name[0])
        {
            case 'b':
                if (name is [_, 'i', 'g', '5'])
                {
                    return CharacterEncoding.Big5;
                }

                return null;
            case 'k':
                if (name is [_, 'o', 'i', '8'])
                {
                    return CharacterEncoding.Koi8R;
                }

                return null;
            case 's':
                if (name is [_, 'j', 'i', 's'])
                {
                    return CharacterEncoding.ShiftJis;
                }

                return null;
            case 'u':
                if (name is [_, 't', 'f', '8'])
                {
                    return CharacterEncoding.Utf8;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength5(ReadOnlySpan<char> name)
    {
        switch (name[2])
        {
            case '8':
                switch (name[3])
                {
                    case '1':
                        if (name is ['c', 'p', _, _, '9'])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    case '6':
                        if (name is ['c', 'p', _, _, '6'])
                        {
                            return CharacterEncoding.Ibm866;
                        }

                        return null;
                    default:
                        return null;
                }
            case '9':
                if (name is ['m', 's', _, '3', '2'])
                {
                    return CharacterEncoding.ShiftJis;
                }

                return null;
            case 'c':
                if (name is ['a', 's', _, 'i', 'i'])
                {
                    return CharacterEncoding.Windows1252;
                }

                return null;
            case 'e':
                if (name is ['g', 'r', _, 'e', 'k'])
                {
                    return CharacterEncoding.Iso88597;
                }

                return null;
            case 'f':
                if (name is ['u', 't', _, '-', '8'])
                {
                    return CharacterEncoding.Utf8;
                }

                return null;
            case 'g':
                if (name is ['x', '-', _, 'b', 'k'])
                {
                    return CharacterEncoding.Gbk;
                }

                return null;
            case 's':
                if (name is ['u', 'c', _, '-', '2'])
                {
                    return CharacterEncoding.Utf16LittleEndian;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength6(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case '0':
                if (name is ['c', 'p', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1250;
                }

                return null;
            case '1':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1251;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    default:
                        return null;
                }
            case '2':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'b', '2', '3', '1', _])
                        {
                            return CharacterEncoding.Gbk;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso88592;
                        }

                        return null;
                    default:
                        return null;
                }
            case '3':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1253;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso88593;
                        }

                        return null;
                    default:
                        return null;
                }
            case '4':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1254;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso88594;
                        }

                        return null;
                    default:
                        return null;
                }
            case '5':
                switch (name[1])
                {
                    case 'a':
                        if (name is ['l', _, 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Windows1254;
                        }

                        return null;
                    case 'p':
                        if (name is ['c', _, '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1255;
                        }

                        return null;
                    case 's':
                        if (name is ['c', _, 'b', 'i', 'g', _])
                        {
                            return CharacterEncoding.Big5;
                        }

                        return null;
                    default:
                        return null;
                }
            case '6':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1256;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 'b', 'm', '8', '6', _])
                        {
                            return CharacterEncoding.Ibm866;
                        }

                        return null;
                    case 'l':
                        if (name is [_, 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso885910;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 't', 'f', '-', '1', _])
                        {
                            return CharacterEncoding.Utf16LittleEndian;
                        }

                        return null;
                    default:
                        return null;
                }
            case '7':
                if (name is ['c', 'p', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1257;
                }

                return null;
            case '8':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1258;
                        }

                        return null;
                    case 'g':
                        if (name is [_, 'r', 'e', 'e', 'k', _])
                        {
                            return CharacterEncoding.Iso88597;
                        }

                        return null;
                    default:
                        return null;
                }
            case '9':
                if (name is ['i', 'b', 'm', '8', '1', _])
                {
                    return CharacterEncoding.Windows1252;
                }

                return null;
            case 'c':
                if (name is ['a', 'r', 'a', 'b', 'i', _])
                {
                    return CharacterEncoding.Iso88596;
                }

                return null;
            case 'l':
                if (name is ['v', 'i', 's', 'u', 'a', _])
                {
                    return CharacterEncoding.Iso88598;
                }

                return null;
            case 'n':
                if (name is ['k', 'o', 'r', 'e', 'a', _])
                {
                    return CharacterEncoding.EucKr;
                }

                return null;
            case 'p':
                if (name is ['e', 'u', 'c', '-', 'j', _])
                {
                    return CharacterEncoding.EucJp;
                }

                return null;
            case 'r':
                switch (name[4])
                {
                    case '-':
                        if (name is ['k', 'o', 'i', '8', _, _])
                        {
                            return CharacterEncoding.Koi8R;
                        }

                        return null;
                    case '_':
                        if (name is ['k', 'o', 'i', '8', _, _])
                        {
                            return CharacterEncoding.Koi8R;
                        }

                        return null;
                    case 'k':
                        if (name is ['e', 'u', 'c', '-', _, _])
                        {
                            return CharacterEncoding.EucKr;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                if (name is ['x', '-', 's', 'j', 'i', _])
                {
                    return CharacterEncoding.ShiftJis;
                }

                return null;
            case 'u':
                if (name is ['k', 'o', 'i', '8', '-', _])
                {
                    return CharacterEncoding.Koi8U;
                }

                return null;
            case 'w':
                if (name is ['h', 'e', 'b', 'r', 'e', _])
                {
                    return CharacterEncoding.Iso88598;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength7(ReadOnlySpan<char> name)
    {
        switch (name[5])
        {
            case '0':
                if (name is ['k', 's', 'c', '5', '6', _, '1'])
                {
                    return CharacterEncoding.EucKr;
                }

                return null;
            case '1':
                if (name is ['g', 'b', '_', '2', '3', _, '2'])
                {
                    return CharacterEncoding.Gbk;
                }

                return null;
            case '2':
                if (name is ['t', 'i', 's', '-', '6', _, '0'])
                {
                    return CharacterEncoding.Windows874;
                }

                return null;
            case '3':
                if (name is ['g', 'b', '1', '8', '0', _, '0'])
                {
                    return CharacterEncoding.Gb18030;
                }

                return null;
            case '7':
                if (name is ['d', 'o', 's', '-', '8', _, '4'])
                {
                    return CharacterEncoding.Windows874;
                }

                return null;
            case '8':
                if (name is ['c', 's', 'k', 'o', 'i', _, 'r'])
                {
                    return CharacterEncoding.Koi8R;
                }

                return null;
            case 'a':
                if (name is ['l', 'o', 'g', 'i', 'c', _, 'l'])
                {
                    return CharacterEncoding.Iso88598I;
                }

                return null;
            case 'd':
                if (name is ['u', 'n', 'i', 'c', 'o', _, 'e'])
                {
                    return CharacterEncoding.Utf16LittleEndian;
                }

                return null;
            case 'g':
                if (name is ['c', 'n', '-', 'b', 'i', _, '5'])
                {
                    return CharacterEncoding.Big5;
                }

                return null;
            case 'k':
                if (name is ['c', 's', 'e', 'u', 'c', _, 'r'])
                {
                    return CharacterEncoding.EucKr;
                }

                return null;
            case 'r':
                if (name is ['k', 'o', 'i', '8', '-', _, 'u'])
                {
                    return CharacterEncoding.Koi8U;
                }

                return null;
            case 's':
                if (name is ['c', 'h', 'i', 'n', 'e', _, 'e'])
                {
                    return CharacterEncoding.Gbk;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength8(ReadOnlySpan<char> name)
    {
        switch (name[7])
        {
            case '0':
                if (name is ['x', '-', 'c', 'p', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1250;
                }

                return null;
            case '1':
                switch (name[0])
                {
                    case 'i':
                        if (name is [_, 's', 'o', '8', '8', '5', '9', _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    case 'k':
                        if (name is [_, 's', 'c', '_', '5', '6', '0', _])
                        {
                            return CharacterEncoding.EucKr;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'c', 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1251;
                        }

                        return null;
                    default:
                        return null;
                }
            case '2':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'g', 'b', '2', '3', '1', _])
                        {
                            return CharacterEncoding.Gbk;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '8', '8', '5', '9', _])
                        {
                            return CharacterEncoding.Iso88592;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'c', 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    default:
                        return null;
                }
            case '3':
                switch (name[0])
                {
                    case 'i':
                        if (name is [_, 's', 'o', '8', '8', '5', '9', _])
                        {
                            return CharacterEncoding.Iso88593;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'c', 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1253;
                        }

                        return null;
                    default:
                        return null;
                }
            case '4':
                switch (name[0])
                {
                    case 'e':
                        if (name is [_, 'c', 'm', 'a', '-', '1', '1', _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '8', '8', '5', '9', _])
                        {
                            return CharacterEncoding.Iso88594;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'c', 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1254;
                        }

                        return null;
                    default:
                        return null;
                }
            case '5':
                switch (name[2])
                {
                    case 'c':
                        if (name is ['x', '-', _, 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1255;
                        }

                        return null;
                    case 'o':
                        if (name is ['i', 's', _, '8', '8', '5', '9', _])
                        {
                            return CharacterEncoding.Iso88595;
                        }

                        return null;
                    case 'x':
                        if (name is ['x', '-', _, '-', 'b', 'i', 'g', _])
                        {
                            return CharacterEncoding.Big5;
                        }

                        return null;
                    default:
                        return null;
                }
            case '6':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 'b', 'm', '8', '6', _])
                        {
                            return CharacterEncoding.Ibm866;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '8', '8', '5', '9', _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'c', 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1256;
                        }

                        return null;
                    default:
                        return null;
                }
            case '7':
                switch (name[0])
                {
                    case 'i':
                        if (name is [_, 's', 'o', '8', '8', '5', '9', _])
                        {
                            return CharacterEncoding.Iso88597;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'c', 'p', '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1257;
                        }

                        return null;
                    default:
                        return null;
                }
            case '8':
                switch (name[3])
                {
                    case '8':
                        if (name is ['i', 's', 'o', _, '8', '5', '9', _])
                        {
                            return CharacterEncoding.Iso88598;
                        }

                        return null;
                    case 'a':
                        if (name is ['e', 'c', 'm', _, '-', '1', '1', _])
                        {
                            return CharacterEncoding.Iso88597;
                        }

                        return null;
                    case 'o':
                        if (name is ['a', 's', 'm', _, '-', '7', '0', _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case 'p':
                        if (name is ['x', '-', 'c', _, '1', '2', '5', _])
                        {
                            return CharacterEncoding.Windows1258;
                        }

                        return null;
                    case 't':
                        if (name is ['e', 'l', 'o', _, '_', '9', '2', _])
                        {
                            return CharacterEncoding.Iso88597;
                        }

                        return null;
                    default:
                        return null;
                }
            case '9':
                if (name is ['i', 's', 'o', '8', '8', '5', '9', _])
                {
                    return CharacterEncoding.Windows1254;
                }

                return null;
            case 'c':
                if (name is ['c', 'y', 'r', 'i', 'l', 'l', 'i', _])
                {
                    return CharacterEncoding.Iso88595;
                }

                return null;
            case 'e':
                switch (name[6])
                {
                    case 'b':
                        if (name is ['u', 't', 'f', '-', '1', '6', _, _])
                        {
                            return CharacterEncoding.Utf16BigEndian;
                        }

                        return null;
                    case 'l':
                        if (name is ['u', 't', 'f', '-', '1', '6', _, _])
                        {
                            return CharacterEncoding.Utf16LittleEndian;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[0])
                {
                    case 'm':
                        if (name is [_, 's', '_', 'k', 'a', 'n', 'j', _])
                        {
                            return CharacterEncoding.ShiftJis;
                        }

                        return null;
                    case 'u':
                        if (name is [_, 's', '-', 'a', 's', 'c', 'i', _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                if (name is ['x', '-', 'e', 'u', 'c', '-', 'j', _])
                {
                    return CharacterEncoding.EucJp;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength9(ReadOnlySpan<char> name)
    {
        switch (name[8])
        {
            case '0':
                if (name is ['i', 's', 'o', '8', '8', '5', '9', '1', _])
                {
                    return CharacterEncoding.Iso885910;
                }

                return null;
            case '1':
                switch (name[7])
                {
                    case '-':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    case '1':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Windows874;
                        }

                        return null;
                    default:
                        return null;
                }
            case '2':
                if (name is ['i', 's', 'o', '8', '8', '5', '9', '-', _])
                {
                    return CharacterEncoding.Iso88592;
                }

                return null;
            case '3':
                switch (name[7])
                {
                    case '-':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso88593;
                        }

                        return null;
                    case '1':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso885913;
                        }

                        return null;
                    default:
                        return null;
                }
            case '4':
                switch (name[7])
                {
                    case '-':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso88594;
                        }

                        return null;
                    case '1':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso885914;
                        }

                        return null;
                    default:
                        return null;
                }
            case '5':
                switch (name[7])
                {
                    case '-':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso88595;
                        }

                        return null;
                    case '1':
                        if (name is ['i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso885915;
                        }

                        return null;
                    default:
                        return null;
                }
            case '6':
                if (name is ['i', 's', 'o', '8', '8', '5', '9', '-', _])
                {
                    return CharacterEncoding.Iso88596;
                }

                return null;
            case '7':
                if (name is ['i', 's', 'o', '8', '8', '5', '9', '-', _])
                {
                    return CharacterEncoding.Iso88597;
                }

                return null;
            case '8':
                switch (name[3])
                {
                    case '-':
                        if (name is ['i', 's', 'o', _, 'i', 'r', '-', '5', _])
                        {
                            return CharacterEncoding.Gbk;
                        }

                        return null;
                    case '8':
                        if (name is ['i', 's', 'o', _, '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88598;
                        }

                        return null;
                    default:
                        return null;
                }
            case '9':
                if (name is ['i', 's', 'o', '8', '8', '5', '9', '-', _])
                {
                    return CharacterEncoding.Windows1254;
                }

                return null;
            case 'e':
                if (name is ['c', 's', 'u', 'n', 'i', 'c', 'o', 'd', _])
                {
                    return CharacterEncoding.Utf16LittleEndian;
                }

                return null;
            case 'h':
                if (name is ['m', 'a', 'c', 'i', 'n', 't', 'o', 's', _])
                {
                    return CharacterEncoding.Macintosh;
                }

                return null;
            case 's':
                switch (name[5])
                {
                    case '-':
                        if (name is ['s', 'h', 'i', 'f', 't', _, 'j', 'i', _])
                        {
                            return CharacterEncoding.ShiftJis;
                        }

                        return null;
                    case '_':
                        if (name is ['s', 'h', 'i', 'f', 't', _, 'j', 'i', _])
                        {
                            return CharacterEncoding.ShiftJis;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength10(ReadOnlySpan<char> name)
    {
        switch (name[9])
        {
            case '0':
                switch (name[3])
                {
                    case '-':
                        switch (name[8])
                        {
                            case '0':
                                if (name is ['i', 's', 'o', _, 'i', 'r', '-', '1', _, _])
                                {
                                    return CharacterEncoding.Windows1252;
                                }

                                return null;
                            case '1':
                                if (name is ['i', 's', 'o', _, 'i', 'r', '-', '1', _, _])
                                {
                                    return CharacterEncoding.Iso88594;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case '2':
                        if (name is ['g', 'b', '_', _, '3', '1', '2', '-', '8', _])
                        {
                            return CharacterEncoding.Gbk;
                        }

                        return null;
                    case '8':
                        if (name is ['i', 's', 'o', _, '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885910;
                        }

                        return null;
                    default:
                        return null;
                }
            case '1':
                switch (name[3])
                {
                    case '-':
                        switch (name[4])
                        {
                            case '8':
                                if (name is ['i', 's', 'o', _, _, '8', '5', '9', '-', _])
                                {
                                    return CharacterEncoding.Windows1252;
                                }

                                return null;
                            case 'i':
                                if (name is ['i', 's', 'o', _, _, 'r', '-', '1', '0', _])
                                {
                                    return CharacterEncoding.Iso88592;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case '8':
                        if (name is ['i', 's', 'o', _, '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Windows874;
                        }

                        return null;
                    case '_':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    default:
                        return null;
                }
            case '2':
                switch (name[3])
                {
                    case '-':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88592;
                        }

                        return null;
                    case '_':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88592;
                        }

                        return null;
                    case 'g':
                        if (name is ['h', 'z', '-', _, 'b', '-', '2', '3', '1', _])
                        {
                            return CharacterEncoding.Replacement;
                        }

                        return null;
                    default:
                        return null;
                }
            case '3':
                switch (name[3])
                {
                    case '-':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88593;
                        }

                        return null;
                    case '8':
                        if (name is ['i', 's', 'o', _, '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885913;
                        }

                        return null;
                    case '_':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88593;
                        }

                        return null;
                    default:
                        return null;
                }
            case '4':
                switch (name[3])
                {
                    case '-':
                        switch (name[4])
                        {
                            case '8':
                                if (name is ['i', 's', 'o', _, _, '8', '5', '9', '-', _])
                                {
                                    return CharacterEncoding.Iso88594;
                                }

                                return null;
                            case 'i':
                                if (name is ['i', 's', 'o', _, _, 'r', '-', '1', '4', _])
                                {
                                    return CharacterEncoding.Iso88595;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case '8':
                        if (name is ['i', 's', 'o', _, '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885914;
                        }

                        return null;
                    case '_':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88594;
                        }

                        return null;
                    default:
                        return null;
                }
            case '5':
                switch (name[3])
                {
                    case '-':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88595;
                        }

                        return null;
                    case '8':
                        if (name is ['i', 's', 'o', _, '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885915;
                        }

                        return null;
                    case '_':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88595;
                        }

                        return null;
                    default:
                        return null;
                }
            case '6':
                switch (name[3])
                {
                    case '-':
                        switch (name[4])
                        {
                            case '8':
                                if (name is ['i', 's', 'o', _, _, '8', '5', '9', '-', _])
                                {
                                    return CharacterEncoding.Iso88596;
                                }

                                return null;
                            case 'i':
                                if (name is ['i', 's', 'o', _, _, 'r', '-', '1', '2', _])
                                {
                                    return CharacterEncoding.Iso88597;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case '_':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    default:
                        return null;
                }
            case '7':
                switch (name[8])
                {
                    case '-':
                        switch (name[3])
                        {
                            case '-':
                                if (name is ['i', 's', 'o', _, '8', '8', '5', '9', _, _])
                                {
                                    return CharacterEncoding.Iso88597;
                                }

                                return null;
                            case '_':
                                if (name is ['i', 's', 'o', _, '8', '8', '5', '9', _, _])
                                {
                                    return CharacterEncoding.Iso88597;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case '2':
                        if (name is ['i', 's', 'o', '-', 'i', 'r', '-', '1', _, _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case '5':
                        if (name is ['i', 's', 'o', '-', 'i', 'r', '-', '1', _, _])
                        {
                            return CharacterEncoding.Iso885910;
                        }

                        return null;
                    default:
                        return null;
                }
            case '8':
                switch (name[8])
                {
                    case '-':
                        switch (name[3])
                        {
                            case '-':
                                if (name is ['i', 's', 'o', _, '8', '8', '5', '9', _, _])
                                {
                                    return CharacterEncoding.Iso88598;
                                }

                                return null;
                            case '_':
                                if (name is ['i', 's', 'o', _, '8', '8', '5', '9', _, _])
                                {
                                    return CharacterEncoding.Iso88598;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case '3':
                        if (name is ['i', 's', 'o', '-', 'i', 'r', '-', '1', _, _])
                        {
                            return CharacterEncoding.Iso88598;
                        }

                        return null;
                    case '4':
                        if (name is ['i', 's', 'o', '-', 'i', 'r', '-', '1', _, _])
                        {
                            return CharacterEncoding.Windows1254;
                        }

                        return null;
                    default:
                        return null;
                }
            case '9':
                switch (name[8])
                {
                    case '-':
                        switch (name[3])
                        {
                            case '-':
                                if (name is ['i', 's', 'o', _, '8', '8', '5', '9', _, _])
                                {
                                    return CharacterEncoding.Windows1254;
                                }

                                return null;
                            case '_':
                                if (name is ['i', 's', 'o', _, '8', '8', '5', '9', _, _])
                                {
                                    return CharacterEncoding.Windows1254;
                                }

                                return null;
                            default:
                                return null;
                        }
                    case '0':
                        if (name is ['i', 's', 'o', '-', 'i', 'r', '-', '1', _, _])
                        {
                            return CharacterEncoding.Iso88593;
                        }

                        return null;
                    case '4':
                        if (name is ['i', 's', 'o', '-', 'i', 'r', '-', '1', _, _])
                        {
                            return CharacterEncoding.EucKr;
                        }

                        return null;
                    default:
                        return null;
                }
            case 's':
                switch (name[0])
                {
                    case 'b':
                        if (name is [_, 'i', 'g', '5', '-', 'h', 'k', 's', 'c', _])
                        {
                            return CharacterEncoding.Big5;
                        }

                        return null;
                    case 'c':
                        if (name is [_, 's', 's', 'h', 'i', 'f', 't', 'j', 'i', _])
                        {
                            return CharacterEncoding.ShiftJis;
                        }

                        return null;
                    default:
                        return null;
                }
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength11(ReadOnlySpan<char> name)
    {
        switch (name[10])
        {
            case '0':
                if (name is ['i', 's', 'o', '-', '8', '8', '5', '9', '-', '1', _])
                {
                    return CharacterEncoding.Iso885910;
                }

                return null;
            case '1':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Windows1252;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '-', '8', '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Windows874;
                        }

                        return null;
                    default:
                        return null;
                }
            case '2':
                if (name is ['c', 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _])
                {
                    return CharacterEncoding.Iso88592;
                }

                return null;
            case '3':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso88593;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '-', '8', '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885913;
                        }

                        return null;
                    default:
                        return null;
                }
            case '4':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso88594;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '-', '8', '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885914;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'i', 'n', 'd', 'o', 'w', 's', '-', '8', '7', _])
                        {
                            return CharacterEncoding.Windows874;
                        }

                        return null;
                    default:
                        return null;
                }
            case '5':
                switch (name[3])
                {
                    case '-':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885915;
                        }

                        return null;
                    case '_':
                        if (name is ['i', 's', 'o', _, '8', '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885915;
                        }

                        return null;
                    case 's':
                        if (name is ['c', 's', 'i', _, 'o', 'l', 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Windows1254;
                        }

                        return null;
                    default:
                        return null;
                }
            case '6':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso885910;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '-', '8', '8', '5', '9', '-', '1', _])
                        {
                            return CharacterEncoding.Iso885916;
                        }

                        return null;
                    default:
                        return null;
                }
            case '9':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _])
                        {
                            return CharacterEncoding.Iso885915;
                        }

                        return null;
                    case 'w':
                        if (name is [_, 'i', 'n', 'd', 'o', 'w', 's', '-', '9', '4', _])
                        {
                            return CharacterEncoding.EucKr;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'e':
                switch (name[9])
                {
                    case '6':
                        if (name is ['c', 's', 'i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case '8':
                        if (name is ['c', 's', 'i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso88598;
                        }

                        return null;
                    case 'f':
                        if (name is ['u', 'n', 'i', 'c', 'o', 'd', 'e', 'f', 'f', _, _])
                        {
                            return CharacterEncoding.Utf16BigEndian;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'f':
                if (name is ['u', 'n', 'i', 'c', 'o', 'd', 'e', 'f', 'e', 'f', _])
                {
                    return CharacterEncoding.Utf16LittleEndian;
                }

                return null;
            case 'h':
                if (name is ['c', 's', 'm', 'a', 'c', 'i', 'n', 't', 'o', 's', _])
                {
                    return CharacterEncoding.Macintosh;
                }

                return null;
            case 'i':
                switch (name[9])
                {
                    case '6':
                        if (name is ['c', 's', 'i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case '8':
                        if (name is ['c', 's', 'i', 's', 'o', '8', '8', '5', '9', _, _])
                        {
                            return CharacterEncoding.Iso88598I;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'j':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '3', '1', _])
                {
                    return CharacterEncoding.ShiftJis;
                }

                return null;
            case 'n':
                switch (name[0])
                {
                    case 'i':
                        if (name is [_, 's', 'o', '-', '2', '0', '2', '2', '-', 'c', _])
                        {
                            return CharacterEncoding.Replacement;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'm', 'a', 'c', '-', 'r', 'o', 'm', 'a', _])
                        {
                            return CharacterEncoding.Macintosh;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'p':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', '2', '0', '2', '2', 'j', _])
                        {
                            return CharacterEncoding.Iso2022Jp;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '-', '2', '0', '2', '2', '-', 'j', _])
                        {
                            return CharacterEncoding.Iso2022Jp;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'r':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', '2', '0', '2', '2', 'k', _])
                        {
                            return CharacterEncoding.Replacement;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '-', '2', '0', '2', '2', '-', 'k', _])
                        {
                            return CharacterEncoding.Replacement;
                        }

                        return null;
                    default:
                        return null;
                }
            case 't':
                if (name is ['r', 'e', 'p', 'l', 'a', 'c', 'e', 'm', 'e', 'n', _])
                {
                    return CharacterEncoding.Replacement;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength12(ReadOnlySpan<char> name)
    {
        switch (name[11])
        {
            case '0':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1250;
                }

                return null;
            case '1':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1251;
                }

                return null;
            case '2':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1252;
                }

                return null;
            case '3':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1253;
                }

                return null;
            case '4':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1254;
                }

                return null;
            case '5':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1255;
                }

                return null;
            case '6':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1256;
                }

                return null;
            case '7':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1257;
                }

                return null;
            case '8':
                if (name is ['w', 'i', 'n', 'd', 'o', 'w', 's', '-', '1', '2', '5', _])
                {
                    return CharacterEncoding.Windows1258;
                }

                return null;
            case 'e':
                switch (name[9])
                {
                    case '6':
                        if (name is ['i', 's', 'o', '-', '8', '8', '5', '9', '-', _, '-', _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case '8':
                        if (name is ['i', 's', 'o', '-', '8', '8', '5', '9', '-', _, '-', _])
                        {
                            return CharacterEncoding.Iso88598;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'i':
                switch (name[9])
                {
                    case '6':
                        if (name is ['i', 's', 'o', '-', '8', '8', '5', '9', '-', _, '-', _])
                        {
                            return CharacterEncoding.Iso88596;
                        }

                        return null;
                    case '8':
                        if (name is ['i', 's', 'o', '-', '8', '8', '5', '9', '-', _, '-', _])
                        {
                            return CharacterEncoding.Iso88598I;
                        }

                        return null;
                    default:
                        return null;
                }
            case 'k':
                if (name is ['s', 'u', 'n', '_', 'e', 'u', '_', 'g', 'r', 'e', 'e', _])
                {
                    return CharacterEncoding.Iso88597;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength13(ReadOnlySpan<char> name)
    {
        switch (name[7])
        {
            case '0':
                if (name is ['c', 's', 'k', 's', 'c', '5', '6', _, '1', '1', '9', '8', '7'])
                {
                    return CharacterEncoding.EucKr;
                }

                return null;
            case '1':
                if (name is ['u', 'n', 'i', 'c', 'o', 'd', 'e', _, '1', 'u', 't', 'f', '8'])
                {
                    return CharacterEncoding.Utf8;
                }

                return null;
            case '2':
                if (name is ['u', 'n', 'i', 'c', 'o', 'd', 'e', _, '0', 'u', 't', 'f', '8'])
                {
                    return CharacterEncoding.Utf8;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength14(ReadOnlySpan<char> name)
    {
        switch (name[13])
        {
            case '7':
                if (name is ['k', 's', '_', 'c', '_', '5', '6', '0', '1', '-', '1', '9', '8', _])
                {
                    return CharacterEncoding.EucKr;
                }

                return null;
            case '8':
                if (name is ['a', 'n', 's', 'i', '_', 'x', '3', '.', '4', '-', '1', '9', '6', _])
                {
                    return CharacterEncoding.Windows1252;
                }

                return null;
            case '9':
                if (name is ['k', 's', '_', 'c', '_', '5', '6', '0', '1', '-', '1', '9', '8', _])
                {
                    return CharacterEncoding.EucKr;
                }

                return null;
            case 'c':
                if (name is ['x', '-', 'm', 'a', 'c', '-', 'c', 'y', 'r', 'i', 'l', 'l', 'i', _])
                {
                    return CharacterEncoding.XMacCyrillic;
                }

                return null;
            case 'd':
                if (name is ['x', '-', 'u', 's', 'e', 'r', '-', 'd', 'e', 'f', 'i', 'n', 'e', _])
                {
                    return CharacterEncoding.XUserDefined;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength15(ReadOnlySpan<char> name)
    {
        switch (name[9])
        {
            case '-':
                if (name is ['i', 's', 'o', '-', '1', '0', '6', '4', '6', _, 'u', 'c', 's', '-', '2'])
                {
                    return CharacterEncoding.Utf16LittleEndian;
                }

                return null;
            case '1':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '7'])
                {
                    return CharacterEncoding.Windows1252;
                }

                return null;
            case '2':
                switch (name[0])
                {
                    case 'c':
                        if (name is [_, 's', 'i', 's', 'o', '5', '8', 'g', 'b', _, '3', '1', '2', '8', '0'])
                        {
                            return CharacterEncoding.Gbk;
                        }

                        return null;
                    case 'i':
                        if (name is [_, 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '7'])
                        {
                            return CharacterEncoding.Iso88592;
                        }

                        return null;
                    case 'x':
                        if (name is [_, '-', 'u', 'n', 'i', 'c', 'o', 'd', 'e', _, '0', 'u', 't', 'f', '8'])
                        {
                            return CharacterEncoding.Utf8;
                        }

                        return null;
                    default:
                        return null;
                }
            case '3':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '8'])
                {
                    return CharacterEncoding.Iso88593;
                }

                return null;
            case '4':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '8'])
                {
                    return CharacterEncoding.Iso88594;
                }

                return null;
            case '5':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '8'])
                {
                    return CharacterEncoding.Iso88595;
                }

                return null;
            case '6':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '7'])
                {
                    return CharacterEncoding.Iso88596;
                }

                return null;
            case '7':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '7'])
                {
                    return CharacterEncoding.Iso88597;
                }

                return null;
            case '8':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '8'])
                {
                    return CharacterEncoding.Iso88598;
                }

                return null;
            case '9':
                if (name is ['i', 's', 'o', '_', '8', '8', '5', '9', '-', _, ':', '1', '9', '8', '9'])
                {
                    return CharacterEncoding.Windows1254;
                }

                return null;
            case 'a':
                if (name is ['x', '-', 'm', 'a', 'c', '-', 'u', 'k', 'r', _, 'i', 'n', 'i', 'a', 'n'])
                {
                    return CharacterEncoding.XMacCyrillic;
                }

                return null;
            case 'c':
                if (name is ['i', 's', 'o', '-', '2', '0', '2', '2', '-', _, 'n', '-', 'e', 'x', 't'])
                {
                    return CharacterEncoding.Replacement;
                }

                return null;
            case 'n':
                if (name is ['c', 's', 'i', 's', 'o', 'l', 'a', 't', 'i', _, 'g', 'r', 'e', 'e', 'k'])
                {
                    return CharacterEncoding.Iso88597;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength16(ReadOnlySpan<char> name)
    {
        switch (name[10])
        {
            case 'a':
                if (name is ['c', 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _, 'r', 'a', 'b', 'i', 'c'])
                {
                    return CharacterEncoding.Iso88596;
                }

                return null;
            case 'h':
                if (name is ['c', 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', _, 'e', 'b', 'r', 'e', 'w'])
                {
                    return CharacterEncoding.Iso88598;
                }

                return null;
            default:
                return null;
        }
    }

    private static CharacterEncoding? FindWithLength17(ReadOnlySpan<char> name)
    {
        if (name is ['u', 'n', 'i', 'c', 'o', 'd', 'e', '-', '1', '-', '1', '-', 'u', 't', 'f', '-', '8'])
        {
            return CharacterEncoding.Utf8;
        }

        return null;
    }

    private static CharacterEncoding? FindWithLength18(ReadOnlySpan<char> name)
    {
        if (name is ['c', 's', 'i', 's', 'o', 'l', 'a', 't', 'i', 'n', 'c', 'y', 'r', 'i', 'l', 'l', 'i', 'c'])
        {
            return CharacterEncoding.Iso88595;
        }

        return null;
    }

    private static CharacterEncoding? FindWithLength19(ReadOnlySpan<char> name)
    {
        if (name is ['c', 's', 'e', 'u', 'c', 'p', 'k', 'd', 'f', 'm', 't', 'j', 'a', 'p', 'a', 'n', 'e', 's', 'e'])
        {
            return CharacterEncoding.EucJp;
        }

        return null;
    }
}
