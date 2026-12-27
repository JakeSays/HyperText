// TableGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Style.Values;

namespace Std.Html.Style;

internal sealed partial class UserStyleGroup
{
    public CssValueKeyword WebkitRtlOrdering { get; set; }

    public StyleColor WebkitTapHighlightColor { get; set; }

    public CssValueKeyword WebkitUserModify { get; set; }

    public CssValue AccentColor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword CaretAnimation { get; set; }

    public CssValue CaretColor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword CaretShape { get; set; }

    public CssValue ColorScheme { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue Cursor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue DynamicRangeLimit { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword ForcedColorAdjust { get; set; }

    public CssValueKeyword Interactivity { get; set; }

    public CssValueKeyword InterpolateSize { get; set; }

    public CssValue MathDepth { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword MathShift { get; set; }

    public CssValueKeyword MathStyle { get; set; }

    public CssValueKeyword PointerEvents { get; set; }

    public CssValueKeyword PrintColorAdjust { get; set; }

    public CssValue ScrollbarColor { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValueKeyword Speak { get; set; }

    public CssValueKeyword UserSelect { get; set; }

    public CssValueKeyword WindowDrag { get; set; }

    public UserStyleGroup Clone()
    {
        return (UserStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(UserStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (WebkitRtlOrdering != other.WebkitRtlOrdering
            || !CssValue.AreEqual(ColorScheme, other.ColorScheme)
            || !CssValue.AreEqual(MathDepth, other.MathDepth)
            || MathShift != other.MathShift
            || MathStyle != other.MathStyle)
        {
            return StyleChange.Layout;
        }

        if (WebkitTapHighlightColor != other.WebkitTapHighlightColor
            || !CssValue.AreEqual(AccentColor, other.AccentColor)
            || !CssValue.AreEqual(CaretColor, other.CaretColor)
            || CaretShape != other.CaretShape
            || !CssValue.AreEqual(DynamicRangeLimit, other.DynamicRangeLimit)
            || ForcedColorAdjust != other.ForcedColorAdjust
            || PrintColorAdjust != other.PrintColorAdjust
            || !CssValue.AreEqual(ScrollbarColor, other.ScrollbarColor))
        {
            return StyleChange.Paint;
        }

        if (WebkitUserModify != other.WebkitUserModify
            || CaretAnimation != other.CaretAnimation
            || !CssValue.AreEqual(Cursor, other.Cursor)
            || Interactivity != other.Interactivity
            || InterpolateSize != other.InterpolateSize
            || PointerEvents != other.PointerEvents
            || Speak != other.Speak
            || UserSelect != other.UserSelect
            || WindowDrag != other.WindowDrag)
        {
            return StyleChange.Invisible;
        }

        return StyleChange.None;
    }
}
