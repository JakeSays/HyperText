// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class BoxStyleGroup
{
    public StyleLength WebkitLineClamp { get; set; }

    public CssValue AspectRatio { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleLength Bottom { get; set; }

    public CssValueKeyword BoxSizing { get; set; }

    public CssValueKeyword Clear { get; set; }

    public CssValue ContainIntrinsicHeight { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public CssValue ContainIntrinsicWidth { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleDisplay Display { get; set; }

    public CssValueKeyword Float { get; set; }

    public StyleLength Height { get; set; }

    public StyleLength Left { get; set; }

    public StyleLength MaxHeight { get; set; }

    public StyleLength MaxWidth { get; set; }

    public StyleLength MinHeight { get; set; }

    public StyleLength MinWidth { get; set; }

    public CssValueKeyword OverflowX { get; set; }

    public CssValueKeyword OverflowY { get; set; }

    public CssValueKeyword Position { get; set; }

    public StyleLength Right { get; set; }

    public CssValueKeyword TableLayout { get; set; }

    public CssValue TextOverflow { get; set; } = CssKeywordValue.Create(CssValueKeyword.Initial);

    public StyleLength Top { get; set; }

    public CssValueKeyword UnicodeBidi { get; set; }

    public StyleLength VerticalAlign { get; set; }

    public StyleLength Width { get; set; }

    public StyleLength ZIndex { get; set; }

    public float Zoom { get; set; }

    public BoxStyleGroup Clone()
    {
        return (BoxStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(BoxStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (WebkitLineClamp != other.WebkitLineClamp
            || !CssValue.AreEqual(AspectRatio, other.AspectRatio)
            || Bottom != other.Bottom
            || BoxSizing != other.BoxSizing
            || Clear != other.Clear
            || !CssValue.AreEqual(ContainIntrinsicHeight, other.ContainIntrinsicHeight)
            || !CssValue.AreEqual(ContainIntrinsicWidth, other.ContainIntrinsicWidth)
            || Display != other.Display
            || Float != other.Float
            || Height != other.Height
            || Left != other.Left
            || MaxHeight != other.MaxHeight
            || MaxWidth != other.MaxWidth
            || MinHeight != other.MinHeight
            || MinWidth != other.MinWidth
            || OverflowX != other.OverflowX
            || OverflowY != other.OverflowY
            || Position != other.Position
            || Right != other.Right
            || TableLayout != other.TableLayout
            || !CssValue.AreEqual(TextOverflow, other.TextOverflow)
            || Top != other.Top
            || UnicodeBidi != other.UnicodeBidi
            || VerticalAlign != other.VerticalAlign
            || Width != other.Width
            || Zoom != other.Zoom)
        {
            return StyleChange.Layout;
        }

        if (ZIndex != other.ZIndex)
        {
            return StyleChange.Paint;
        }

        return StyleChange.None;
    }
}
