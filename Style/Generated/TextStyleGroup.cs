// TableGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Style.Values;

namespace Std.Html.Style;

internal sealed partial class TextStyleGroup
{
    public StyleTextLines WebkitTextDecorationsInEffect { get; set; }

    public StyleColor WebkitTextFillColor { get; set; }

    public CssValueKeyword WebkitTextSecurity { get; set; }

    public StyleColor WebkitTextStrokeColor { get; set; }

    public float WebkitTextStrokeWidth { get; set; }

    public StyleColor Color { get; set; }

    public CssValueKeyword Direction { get; set; }

    public CssValue HyphenateCharacter { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue HyphenateLimitChars { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword Hyphens { get; set; }

    public CssValueKeyword LineBreak { get; set; }

    public StyleLength LineHeight { get; set; }

    public CssValueKeyword OverflowWrap { get; set; }

    public CssValueKeyword RubyAlign { get; set; }

    public CssValue RubyOverhang { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue RubyPosition { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleLength TabSize { get; set; }

    public CssValueKeyword TextAlign { get; set; }

    public CssValueKeyword TextAlignLast { get; set; }

    public CssValueKeyword TextAutospace { get; set; }

    public CssValue TextBoxEdge { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword TextCombineUpright { get; set; }

    public CssValueKeyword TextDecorationSkipInk { get; set; }

    public StyleColor TextEmphasisColor { get; set; }

    public CssValue TextEmphasisPosition { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TextEmphasisStyle { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TextFit { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TextIndent { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword TextJustify { get; set; }

    public CssValueKeyword TextOrientation { get; set; }

    public CssValue TextShadow { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword TextSpacingTrim { get; set; }

    public CssValueKeyword TextTransform { get; set; }

    public StyleLength TextUnderlineOffset { get; set; }

    public CssValue TextUnderlinePosition { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword TextWrapMode { get; set; }

    public CssValueKeyword TextWrapStyle { get; set; }

    public CssValueKeyword Visibility { get; set; }

    public CssValueKeyword WhiteSpaceCollapse { get; set; }

    public CssValueKeyword WordBreak { get; set; }

    public CssValueKeyword WritingMode { get; set; }

    public TextStyleGroup Clone()
    {
        return (TextStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(TextStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (WebkitTextDecorationsInEffect != other.WebkitTextDecorationsInEffect
            || WebkitTextSecurity != other.WebkitTextSecurity
            || WebkitTextStrokeWidth != other.WebkitTextStrokeWidth
            || Direction != other.Direction
            || !CssValue.AreEqual(HyphenateCharacter, other.HyphenateCharacter)
            || !CssValue.AreEqual(HyphenateLimitChars, other.HyphenateLimitChars)
            || Hyphens != other.Hyphens
            || LineBreak != other.LineBreak
            || LineHeight != other.LineHeight
            || OverflowWrap != other.OverflowWrap
            || RubyAlign != other.RubyAlign
            || !CssValue.AreEqual(RubyOverhang, other.RubyOverhang)
            || !CssValue.AreEqual(RubyPosition, other.RubyPosition)
            || TabSize != other.TabSize
            || TextAlign != other.TextAlign
            || TextAlignLast != other.TextAlignLast
            || TextAutospace != other.TextAutospace
            || !CssValue.AreEqual(TextBoxEdge, other.TextBoxEdge)
            || TextCombineUpright != other.TextCombineUpright
            || !CssValue.AreEqual(TextEmphasisPosition, other.TextEmphasisPosition)
            || !CssValue.AreEqual(TextEmphasisStyle, other.TextEmphasisStyle)
            || !CssValue.AreEqual(TextFit, other.TextFit)
            || !CssValue.AreEqual(TextIndent, other.TextIndent)
            || TextJustify != other.TextJustify
            || TextOrientation != other.TextOrientation
            || TextSpacingTrim != other.TextSpacingTrim
            || TextTransform != other.TextTransform
            || !CssValue.AreEqual(TextUnderlinePosition, other.TextUnderlinePosition)
            || TextWrapMode != other.TextWrapMode
            || TextWrapStyle != other.TextWrapStyle
            || WhiteSpaceCollapse != other.WhiteSpaceCollapse
            || WordBreak != other.WordBreak
            || WritingMode != other.WritingMode)
        {
            return StyleChange.Layout;
        }

        if (WebkitTextFillColor != other.WebkitTextFillColor
            || WebkitTextStrokeColor != other.WebkitTextStrokeColor
            || Color != other.Color
            || TextDecorationSkipInk != other.TextDecorationSkipInk
            || TextEmphasisColor != other.TextEmphasisColor
            || !CssValue.AreEqual(TextShadow, other.TextShadow)
            || TextUnderlineOffset != other.TextUnderlineOffset
            || Visibility != other.Visibility)
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
