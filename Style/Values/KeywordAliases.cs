using HyperText.Css;

namespace HyperText.Style.Values;

// Old words that mean the same as a word of today's standards. Computed values only contain the new
// ones.
internal static class KeywordAliases
{
    public static CssValueKeyword Normalize(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.WebkitIsolate => CssValueKeyword.Isolate,
            CssValueKeyword.WebkitIsolateOverride => CssValueKeyword.IsolateOverride,
            CssValueKeyword.WebkitPlaintext => CssValueKeyword.Plaintext,
            CssValueKeyword.WebkitAuto => CssValueKeyword.Start,
            CssValueKeyword.WebkitMinContent => CssValueKeyword.MinContent,
            CssValueKeyword.WebkitMaxContent => CssValueKeyword.MaxContent,
            CssValueKeyword.WebkitFitContent => CssValueKeyword.FitContent,
            CssValueKeyword.WebkitFillAvailable => CssValueKeyword.Stretch,
            CssValueKeyword.WebkitGrab => CssValueKeyword.Grab,
            CssValueKeyword.WebkitGrabbing => CssValueKeyword.Grabbing,
            CssValueKeyword.WebkitZoomIn => CssValueKeyword.ZoomIn,
            CssValueKeyword.WebkitZoomOut => CssValueKeyword.ZoomOut,
            CssValueKeyword.InlineAxis => CssValueKeyword.Horizontal,
            CssValueKeyword.BlockAxis => CssValueKeyword.Vertical,

            // Outlook still uses these writing modes. The direction of the lines comes from another
            // property.
            CssValueKeyword.LrTb or CssValueKeyword.RlTb or CssValueKeyword.Lr or CssValueKeyword.Rl => CssValueKeyword.HorizontalTb,
            CssValueKeyword.TbRl or CssValueKeyword.Tb => CssValueKeyword.VerticalRl,
            _ => keyword,
        };
    }

    // The box that a background relates to.
    public static CssValueKeyword NormalizeBox(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Border => CssValueKeyword.BorderBox,
            CssValueKeyword.Padding => CssValueKeyword.PaddingBox,
            CssValueKeyword.Content => CssValueKeyword.ContentBox,
            _ => keyword,
        };
    }
}
