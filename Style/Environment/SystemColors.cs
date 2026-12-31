using System;
using HyperText.Css;
using HyperText.Css.Colors;

namespace HyperText.Style.Environment;

// The colors of the host for words such as "canvas". The defaults are those of Chromium, for a
// light and a dark page.
internal sealed class SystemColors
{
    public static readonly SystemColors Default = new();

    private const uint Black = 0xFF000000;
    private const uint White = 0xFFFFFFFF;
    private const uint DarkCanvas = 0xFF121212;

    public CssColor Accent { get; } = CssColor.CreateFromBytes(0xFF0075FF);

    public CssColor AccentText { get; } = CssColor.CreateFromBytes(White);

    // Selected text
    public CssColor Highlight { get; } = CssColor.CreateFromBytes(0xCC0041C6);

    public CssColor HighlightText { get; } = CssColor.CreateFromBytes(White);

    public CssColor GetColor(CssValueKeyword keyword, bool isDark)
    {
        return keyword switch
        {
            CssValueKeyword.Accentcolor => Accent,
            CssValueKeyword.Accentcolortext => AccentText,
            CssValueKeyword.Highlight => Highlight,
            CssValueKeyword.Highlighttext => HighlightText,
            _ => CssColor.CreateFromBytes(FindBytes(keyword, isDark)),
        };
    }

    // The bytes are alpha, red, green and blue.
    private static uint FindBytes(CssValueKeyword keyword, bool isDark)
    {
        switch (keyword)
        {
            case CssValueKeyword.Canvas:
            case CssValueKeyword.Window:
            case CssValueKeyword.Background:
            case CssValueKeyword.Appworkspace:
            case CssValueKeyword.Activecaption:
            case CssValueKeyword.Inactivecaption:
            case CssValueKeyword.Infobackground:
            case CssValueKeyword.Menu:
            case CssValueKeyword.Scrollbar:
                return Select(White, DarkCanvas);
            case CssValueKeyword.Canvastext:
            case CssValueKeyword.Windowtext:
            case CssValueKeyword.Windowframe:
            case CssValueKeyword.Activeborder:
            case CssValueKeyword.Inactiveborder:
            case CssValueKeyword.Buttonborder:
            case CssValueKeyword.Buttontext:
            case CssValueKeyword.Captiontext:
            case CssValueKeyword.Fieldtext:
            case CssValueKeyword.Infotext:
            case CssValueKeyword.Menutext:
            case CssValueKeyword.Threeddarkshadow:
            case CssValueKeyword.Threedhighlight:
            case CssValueKeyword.Threedlightshadow:
            case CssValueKeyword.Threedshadow:
                return Select(Black, White);
            case CssValueKeyword.Buttonface:
            case CssValueKeyword.Buttonhighlight:
            case CssValueKeyword.Buttonshadow:
            case CssValueKeyword.Threedface:
                return Select(0xFFEFEFEF, 0xFF6B6B6B);
            case CssValueKeyword.Field:
                return Select(White, 0xFF3B3B3B);
            case CssValueKeyword.Graytext:
            case CssValueKeyword.Inactivecaptiontext:
                return 0xFF808080;
            case CssValueKeyword.Linktext:
            case CssValueKeyword.WebkitLink:
                return Select(0xFF0000EE, 0xFF9E9EFF);
            case CssValueKeyword.Visitedtext:
                return Select(0xFF551A8B, 0xFFD0ADF0);
            case CssValueKeyword.Activetext:
                return 0xFFFF0000;
            case CssValueKeyword.WebkitActivelink:
                return Select(0xFFFF0000, 0xFFFF9E9E);
            case CssValueKeyword.Mark:
                return 0xFFFFFF00;
            case CssValueKeyword.Marktext:
                return Black;
            case CssValueKeyword.Selecteditem:
                return Select(0xFF1967D2, 0xFF99C8FF);
            case CssValueKeyword.Selecteditemtext:
                return Select(White, 0xFF3B3B3B);
            case CssValueKeyword.WebkitFocusRingColor:
                return Select(0xFF101010, 0xFFEEEEEE);
            default:
                throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The keyword is not a system color.");
        }

        uint Select(uint light, uint dark)
        {
            return isDark
                ? dark
                : light;
        }
    }
}
