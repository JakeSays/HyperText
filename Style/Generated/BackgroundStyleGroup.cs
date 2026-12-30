// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class BackgroundStyleGroup
{
    public CssValue BackgroundAttachment { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackgroundBlendMode { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackgroundClip { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleColor BackgroundColor { get; set; }

    public CssValue BackgroundImage { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackgroundOrigin { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackgroundPositionX { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackgroundPositionY { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackgroundRepeat { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackgroundSize { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public BackgroundStyleGroup Clone()
    {
        return (BackgroundStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(BackgroundStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (!CssValue.AreEqual(BackgroundAttachment, other.BackgroundAttachment)
            || !CssValue.AreEqual(BackgroundBlendMode, other.BackgroundBlendMode)
            || !CssValue.AreEqual(BackgroundClip, other.BackgroundClip)
            || BackgroundColor != other.BackgroundColor
            || !CssValue.AreEqual(BackgroundImage, other.BackgroundImage)
            || !CssValue.AreEqual(BackgroundOrigin, other.BackgroundOrigin)
            || !CssValue.AreEqual(BackgroundPositionX, other.BackgroundPositionX)
            || !CssValue.AreEqual(BackgroundPositionY, other.BackgroundPositionY)
            || !CssValue.AreEqual(BackgroundRepeat, other.BackgroundRepeat)
            || !CssValue.AreEqual(BackgroundSize, other.BackgroundSize))
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
