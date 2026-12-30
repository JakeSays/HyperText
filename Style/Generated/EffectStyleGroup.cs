// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class EffectStyleGroup
{
    public CssValue WebkitMaskBoxImageOutset { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitMaskBoxImageRepeat { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitMaskBoxImageSlice { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitMaskBoxImageSource { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitMaskBoxImageWidth { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitMaskPositionX { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitMaskPositionY { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue BackdropFilter { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword BackfaceVisibility { get; set; }

    public CssValue BoxShadow { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue Clip { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ClipPath { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue Filter { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword Isolation { get; set; }

    public CssValue MaskClip { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MaskComposite { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MaskImage { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MaskMode { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MaskOrigin { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MaskRepeat { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MaskSize { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword MaskType { get; set; }

    public CssValueKeyword MixBlendMode { get; set; }

    public CssValueKeyword ObjectFit { get; set; }

    public CssValue ObjectPosition { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ObjectViewBox { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public float Opacity { get; set; }

    public CssValue Perspective { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue PerspectiveOrigin { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue Rotate { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue Scale { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue Transform { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword TransformBox { get; set; }

    public CssValue TransformOrigin { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword TransformStyle { get; set; }

    public CssValue Translate { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WillChange { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public EffectStyleGroup Clone()
    {
        return (EffectStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(EffectStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (!CssValue.AreEqual(WillChange, other.WillChange))
        {
            return StyleChange.Layout;
        }

        if (!CssValue.AreEqual(WebkitMaskBoxImageOutset, other.WebkitMaskBoxImageOutset)
            || !CssValue.AreEqual(WebkitMaskBoxImageRepeat, other.WebkitMaskBoxImageRepeat)
            || !CssValue.AreEqual(WebkitMaskBoxImageSlice, other.WebkitMaskBoxImageSlice)
            || !CssValue.AreEqual(WebkitMaskBoxImageSource, other.WebkitMaskBoxImageSource)
            || !CssValue.AreEqual(WebkitMaskBoxImageWidth, other.WebkitMaskBoxImageWidth)
            || !CssValue.AreEqual(WebkitMaskPositionX, other.WebkitMaskPositionX)
            || !CssValue.AreEqual(WebkitMaskPositionY, other.WebkitMaskPositionY)
            || !CssValue.AreEqual(BackdropFilter, other.BackdropFilter)
            || BackfaceVisibility != other.BackfaceVisibility
            || !CssValue.AreEqual(BoxShadow, other.BoxShadow)
            || !CssValue.AreEqual(Clip, other.Clip)
            || !CssValue.AreEqual(ClipPath, other.ClipPath)
            || !CssValue.AreEqual(Filter, other.Filter)
            || Isolation != other.Isolation
            || !CssValue.AreEqual(MaskClip, other.MaskClip)
            || !CssValue.AreEqual(MaskComposite, other.MaskComposite)
            || !CssValue.AreEqual(MaskImage, other.MaskImage)
            || !CssValue.AreEqual(MaskMode, other.MaskMode)
            || !CssValue.AreEqual(MaskOrigin, other.MaskOrigin)
            || !CssValue.AreEqual(MaskRepeat, other.MaskRepeat)
            || !CssValue.AreEqual(MaskSize, other.MaskSize)
            || MaskType != other.MaskType
            || MixBlendMode != other.MixBlendMode
            || ObjectFit != other.ObjectFit
            || !CssValue.AreEqual(ObjectPosition, other.ObjectPosition)
            || !CssValue.AreEqual(ObjectViewBox, other.ObjectViewBox)
            || Opacity != other.Opacity
            || !CssValue.AreEqual(Perspective, other.Perspective)
            || !CssValue.AreEqual(PerspectiveOrigin, other.PerspectiveOrigin)
            || !CssValue.AreEqual(Rotate, other.Rotate)
            || !CssValue.AreEqual(Scale, other.Scale)
            || !CssValue.AreEqual(Transform, other.Transform)
            || TransformBox != other.TransformBox
            || !CssValue.AreEqual(TransformOrigin, other.TransformOrigin)
            || TransformStyle != other.TransformStyle
            || !CssValue.AreEqual(Translate, other.Translate))
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
