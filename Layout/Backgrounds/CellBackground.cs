using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Backgrounds;

// The part of the background of a column, a section or a row that is visible in one cell
internal readonly struct CellBackground
{
    public BoxFragment Cell { get; }

    public PhysicalOffset CellOffset { get; }

    // The cell, and the place of the whole column, section or row
    public BackgroundArea Area { get; }

    // The area inside of the shared borders if they do not cover the background, or null
    public PaintRect? Clip { get; }

    public CellBackground(BoxFragment cell, PhysicalOffset cellOffset, BackgroundArea area, PaintRect? clip)
    {
        Cell = cell;
        CellOffset = cellOffset;
        Area = area;
        Clip = clip;
    }
}
