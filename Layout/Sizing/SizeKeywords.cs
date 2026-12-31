using System;
using HyperText.Css;
using HyperText.Layout.Styles;
using HyperText.Style.Values;

namespace HyperText.Layout.Sizing;

internal static class SizeKeywords
{
    // The word of a size, or the word that "calc-size()" starts with. The result is null for a
    // length.
    public static SizeKeyword? Find(StyleLength length)
    {
        return length.FindSizeKeyword() switch
        {
            null or CssValueKeyword.Any => null,
            CssValueKeyword.Auto => SizeKeyword.Auto,
            CssValueKeyword.None => SizeKeyword.None,
            CssValueKeyword.Stretch => SizeKeyword.Stretch,
            CssValueKeyword.FitContent => SizeKeyword.FitContent,
            CssValueKeyword.MinContent => SizeKeyword.MinContent,
            CssValueKeyword.MaxContent => SizeKeyword.MaxContent,
            CssValueKeyword.Content => SizeKeyword.Content,
            var keyword => throw new InvalidOperationException($"The word '{keyword}' is not a size."),
        };
    }

    // Whether the size depends on the content.
    public static bool IsContent(SizeKeyword? keyword)
    {
        return keyword is
            SizeKeyword.FitContent or
            SizeKeyword.MinContent or
            SizeKeyword.MaxContent or
            SizeKeyword.MinIntrinsic or
            SizeKeyword.Content;
    }
}
