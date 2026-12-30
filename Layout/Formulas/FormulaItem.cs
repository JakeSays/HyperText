using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Formulas;

// A part of a formula after its own layout.
internal sealed class FormulaItem
{
    public LayoutBox Box { get; }

    public LayoutResult Result { get; }

    public BoxStrut Margins { get; }

    // The size of the box inside of its margins
    public LogicalSize Size { get; }

    // The distance of the baseline from the upper edge of the box
    public LayoutUnit Baseline { get; }

    // The parts above and below the baseline together with the margins
    public LayoutUnit Ascent => Margins.BlockStart + Baseline;

    public LayoutUnit Descent => Size.Block + Margins.BlockEnd - Baseline;

    // The width together with the margins
    public LayoutUnit OuterWidth => Size.Inline + Margins.InlineSum;

    // How much the upper part of a large operator leans to the right
    public LayoutUnit ItalicCorrection => Result.Box.Formula?.ItalicCorrection ?? LayoutUnit.Zero;

    public FormulaItem(LayoutBox box, LayoutResult result, BoxStrut margins, LogicalSize size, LayoutUnit baseline)
    {
        Box = box;
        Result = result;
        Margins = margins;
        Size = size;
        Baseline = baseline;
    }
}
