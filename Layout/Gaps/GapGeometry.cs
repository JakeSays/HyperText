using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;

namespace HyperText.Layout.Gaps;

// The gaps in a grid, in a flexbox or between columns of text, for the rules of the properties
// "column-rule" and "row-rule". The gaps between columns belong to the axis of the columns. See
// https://drafts.csswg.org/css-gaps-1/.
internal abstract class GapGeometry
{
    // Everything between the edges of the content
    public abstract LogicalRect Content { get; }

    // The meaning of the value "normal" for the properties "column-rule-visibility-items" and
    // "row-rule-visibility-items"
    public abstract CssValueKeyword NormalVisibility { get; }

    // How many cells the search for the ends of the rules visits
    public abstract long CellCount { get; }

    // The meaning of the value "normal" for the properties "column-rule-break" and "row-rule-break"
    public virtual CssValueKeyword GetNormalBreak(GridAxis axis)
    {
        return CssValueKeyword.Normal;
    }

    public abstract int GetCount(GridAxis axis);

    // Whether this is a gap, and not only something that interrupts those in the other direction.
    public virtual bool CanHaveRule(GridAxis axis, int gap)
    {
        return true;
    }

    // The place in the middle of a gap
    public abstract LayoutUnit GetCenter(GridAxis axis, int gap);

    // The largest gap in the other direction
    public abstract LayoutUnit GetCrossingSize(GridAxis axis);

    // The place of the gap in the lists of the style. In a reversed flexbox, this is not the place
    // on the screen.
    public abstract int GetValueIndex(GridAxis axis, int gap);

    // The number of gaps that share the lists of the style. If the box continues on other pages,
    // the gaps there belong to them.
    public abstract int GetValueCount(GridAxis axis);

    // What is beside a part of a gap. The first part is that before the first crossing.
    public abstract GapState GetState(GridAxis axis, int gap, int part);

    // Adds all crossings in their order, with the edges of the content.
    public abstract void FindCrossings(GridAxis axis, int gap, List<GapCrossing> crossings);
}
