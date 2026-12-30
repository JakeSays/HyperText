// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class RareStyleGroup
{
    public CssValue WebkitBoxReflect { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitPerspectiveOriginX { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitPerspectiveOriginY { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitTransformOriginX { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitTransformOriginY { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue WebkitTransformOriginZ { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword WebkitUserDrag { get; set; }

    public CssValue AnchorName { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue AnchorScope { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword Appearance { get; set; }

    public CssValue Contain { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ContainerName { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ContainerType { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue Content { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ContentVisibility { get; set; }

    public CssValue CounterIncrement { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue CounterReset { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue CounterSet { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword FieldSizing { get; set; }

    public CssValueKeyword FrameSizing { get; set; }

    public CssValue InitialLetter { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue InterestDelayEnd { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue InterestDelayStart { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue MarginTrim { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue OffsetAnchor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue OffsetDistance { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue OffsetPath { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue OffsetPosition { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue OffsetRotate { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword Overlay { get; set; }

    public CssValue PositionAnchor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue PositionArea { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue PositionTryFallbacks { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword PositionTryOrder { get; set; }

    public CssValue PositionVisibility { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ReadingFlow { get; set; }

    public int ReadingOrder { get; set; }

    public CssValueKeyword Resize { get; set; }

    public float ShapeImageThreshold { get; set; }

    public CssValue ShapeMargin { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ShapeOutside { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword TextBoxTrim { get; set; }

    public CssValue TouchAction { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue TriggerScope { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public RareStyleGroup Clone()
    {
        return (RareStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(RareStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (!CssValue.AreEqual(WebkitPerspectiveOriginX, other.WebkitPerspectiveOriginX)
            || !CssValue.AreEqual(WebkitPerspectiveOriginY, other.WebkitPerspectiveOriginY)
            || !CssValue.AreEqual(WebkitTransformOriginX, other.WebkitTransformOriginX)
            || !CssValue.AreEqual(WebkitTransformOriginY, other.WebkitTransformOriginY)
            || !CssValue.AreEqual(WebkitTransformOriginZ, other.WebkitTransformOriginZ)
            || !CssValue.AreEqual(AnchorName, other.AnchorName)
            || !CssValue.AreEqual(AnchorScope, other.AnchorScope)
            || Appearance != other.Appearance
            || !CssValue.AreEqual(Contain, other.Contain)
            || !CssValue.AreEqual(ContainerName, other.ContainerName)
            || !CssValue.AreEqual(ContainerType, other.ContainerType)
            || !CssValue.AreEqual(Content, other.Content)
            || ContentVisibility != other.ContentVisibility
            || !CssValue.AreEqual(CounterIncrement, other.CounterIncrement)
            || !CssValue.AreEqual(CounterReset, other.CounterReset)
            || !CssValue.AreEqual(CounterSet, other.CounterSet)
            || FieldSizing != other.FieldSizing
            || FrameSizing != other.FrameSizing
            || !CssValue.AreEqual(InitialLetter, other.InitialLetter)
            || !CssValue.AreEqual(MarginTrim, other.MarginTrim)
            || !CssValue.AreEqual(OffsetAnchor, other.OffsetAnchor)
            || !CssValue.AreEqual(OffsetDistance, other.OffsetDistance)
            || !CssValue.AreEqual(OffsetPath, other.OffsetPath)
            || !CssValue.AreEqual(OffsetPosition, other.OffsetPosition)
            || !CssValue.AreEqual(OffsetRotate, other.OffsetRotate)
            || !CssValue.AreEqual(PositionAnchor, other.PositionAnchor)
            || !CssValue.AreEqual(PositionArea, other.PositionArea)
            || !CssValue.AreEqual(PositionTryFallbacks, other.PositionTryFallbacks)
            || PositionTryOrder != other.PositionTryOrder
            || !CssValue.AreEqual(PositionVisibility, other.PositionVisibility)
            || ReadingFlow != other.ReadingFlow
            || ReadingOrder != other.ReadingOrder
            || ShapeImageThreshold != other.ShapeImageThreshold
            || !CssValue.AreEqual(ShapeMargin, other.ShapeMargin)
            || !CssValue.AreEqual(ShapeOutside, other.ShapeOutside)
            || TextBoxTrim != other.TextBoxTrim
            || !CssValue.AreEqual(TriggerScope, other.TriggerScope))
        {
            return StyleChange.Layout;
        }

        if (!CssValue.AreEqual(WebkitBoxReflect, other.WebkitBoxReflect)
            || Overlay != other.Overlay)
        {
            return StyleChange.Paint;
        }

        if (WebkitUserDrag != other.WebkitUserDrag
            || !CssValue.AreEqual(InterestDelayEnd, other.InterestDelayEnd)
            || !CssValue.AreEqual(InterestDelayStart, other.InterestDelayStart)
            || Resize != other.Resize
            || !CssValue.AreEqual(TouchAction, other.TouchAction))
        {
            return StyleChange.Invisible;
        }

        return StyleChange.None;
    }
}
