using HyperText.Layout.Geometry;
using HyperText.Layout.Text;

namespace HyperText.Layout.Formulas;

// What the painter draws for a part of a formula in addition to the boxes in it.
internal sealed class FormulaParts
{
    // The line of a fraction or root. Its upper edge is the middle of the drawn line.
    public PhysicalRect? Bar { get; set; }

    // The large operator or the sign of a root, or null if there is none
    public ShapedText? Symbol { get; set; }

    // Where the symbol starts on the baseline
    public PhysicalOffset SymbolOrigin { get; set; }

    // Whether the symbol is visible instead of the text in the box.
    public bool ReplacesText { get; set; }

    // How much the upper part of a large operator leans to the right. An index below it moves to the left by this distance.
    public LayoutUnit ItalicCorrection { get; set; }
}
