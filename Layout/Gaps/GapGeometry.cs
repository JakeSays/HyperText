using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Grids;

namespace Std.Html.Layout.Gaps;

// The gaps in a grid or in a flexbox, for the rules of the properties "column-rule" and "row-rule". The gaps between columns belong to the
// axis of the columns. See https://drafts.csswg.org/css-gaps-1/.
internal abstract class GapGeometry
{
    // Everything between the edges of the content
    public abstract LogicalRect Content { get; }

    // The meaning of the value "normal" for the properties "column-rule-visibility-items" and "row-rule-visibility-items"
    public abstract CssValueKeyword NormalVisibility { get; }

    // How many cells the search for the ends of the rules visits
    public abstract long CellCount { get; }

    public abstract int GetCount(GridAxis axis);

    // The place in the middle of a gap
    public abstract LayoutUnit GetCenter(GridAxis axis, int gap);

    // The largest gap in the other direction
    public abstract LayoutUnit GetCrossingSize(GridAxis axis);

    // The place of the gap in the lists of the style. In a reversed flexbox, this is not the place on the screen.
    public abstract int GetValueIndex(GridAxis axis, int gap);

    // What is beside a part of a gap. The first part is that before the first crossing.
    public abstract GapState GetState(GridAxis axis, int gap, int part);

    // Adds all crossings in their order, with the edges of the content.
    public abstract void FindCrossings(GridAxis axis, int gap, List<GapCrossing> crossings);
}
