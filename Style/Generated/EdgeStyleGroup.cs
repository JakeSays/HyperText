// CodeGenerator produced this file from CssLonghands.txt. Change that file and run the tool again.

using HyperText.Style.Values;

namespace HyperText.Style;

internal sealed partial class EdgeStyleGroup
{
    public StyleLength MarginBottom { get; set; }

    public StyleLength MarginLeft { get; set; }

    public StyleLength MarginRight { get; set; }

    public StyleLength MarginTop { get; set; }

    public StyleLength PaddingBottom { get; set; }

    public StyleLength PaddingLeft { get; set; }

    public StyleLength PaddingRight { get; set; }

    public StyleLength PaddingTop { get; set; }

    public EdgeStyleGroup Clone()
    {
        return (EdgeStyleGroup)MemberwiseClone();
    }

    public StyleChange Compare(EdgeStyleGroup other)
    {
        if (ReferenceEquals(this, other))
        {
            return StyleChange.None;
        }

        if (MarginBottom != other.MarginBottom
            || MarginLeft != other.MarginLeft
            || MarginRight != other.MarginRight
            || MarginTop != other.MarginTop
            || PaddingBottom != other.PaddingBottom
            || PaddingLeft != other.PaddingLeft
            || PaddingRight != other.PaddingRight
            || PaddingTop != other.PaddingTop)
        {
            return StyleChange.Layout;
        }

        return StyleChange.None;
    }
}
