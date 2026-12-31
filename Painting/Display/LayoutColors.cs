using HyperText.Layout.Borders;
using HyperText.Layout.Styles;

namespace HyperText.Painting.Display;

// The colors for the screen of everything whose color comes from the layout
internal static class LayoutColors
{
    extension(Shadow shadow)
    {
        public PaintColor PaintColor => PaintColor.Create(shadow.Color);
    }

    extension(PlacedRule rule)
    {
        public PaintColor PaintColor => PaintColor.Create(rule.Color);
    }
}
