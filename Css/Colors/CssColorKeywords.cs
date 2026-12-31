namespace HyperText.Css.Colors;

// The keywords that stand for a color.
internal static class CssColorKeywords
{
    public static bool IsColor(CssValueKeyword keyword)
    {
        return CssNamedColors.Find(keyword) is not null
            || IsSystemColor(keyword)
            || keyword is
                CssValueKeyword.Transparent or
                CssValueKeyword.Currentcolor or
                CssValueKeyword.WebkitLink or
                CssValueKeyword.WebkitActivelink or
                CssValueKeyword.WebkitFocusRingColor;
    }

    // Whether the color comes from the theme of the host. Some of these names are old, but pages
    // can still use them.
    public static bool IsSystemColor(CssValueKeyword keyword)
    {
        return keyword is
            CssValueKeyword.Accentcolor or
            CssValueKeyword.Accentcolortext or
            CssValueKeyword.Activeborder or
            CssValueKeyword.Activecaption or
            CssValueKeyword.Activetext or
            CssValueKeyword.Appworkspace or
            CssValueKeyword.Background or
            CssValueKeyword.Buttonborder or
            CssValueKeyword.Buttonface or
            CssValueKeyword.Buttonhighlight or
            CssValueKeyword.Buttonshadow or
            CssValueKeyword.Buttontext or
            CssValueKeyword.Canvas or
            CssValueKeyword.Canvastext or
            CssValueKeyword.Captiontext or
            CssValueKeyword.Field or
            CssValueKeyword.Fieldtext or
            CssValueKeyword.Graytext or
            CssValueKeyword.Highlight or
            CssValueKeyword.Highlighttext or
            CssValueKeyword.Inactiveborder or
            CssValueKeyword.Inactivecaption or
            CssValueKeyword.Inactivecaptiontext or
            CssValueKeyword.Infobackground or
            CssValueKeyword.Infotext or
            CssValueKeyword.Linktext or
            CssValueKeyword.Mark or
            CssValueKeyword.Marktext or
            CssValueKeyword.Menu or
            CssValueKeyword.Menutext or
            CssValueKeyword.Scrollbar or
            CssValueKeyword.Selecteditem or
            CssValueKeyword.Selecteditemtext or
            CssValueKeyword.Threeddarkshadow or
            CssValueKeyword.Threedface or
            CssValueKeyword.Threedhighlight or
            CssValueKeyword.Threedlightshadow or
            CssValueKeyword.Threedshadow or
            CssValueKeyword.Visitedtext or
            CssValueKeyword.Window or
            CssValueKeyword.Windowframe or
            CssValueKeyword.Windowtext;
    }
}
