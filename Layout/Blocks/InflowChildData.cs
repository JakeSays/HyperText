using HyperText.Layout.Geometry;

namespace HyperText.Layout.Blocks;

// What a block knows about a child before the layout of the child.
internal struct InflowChildData
{
    // The position of the child in the formatting context, if its margins do not collapse with
    // others.
    public FlowOffset EstimatedOffset { get; }

    // The margins before the child, including its own
    public MarginStrut MarginStrut { get; set; }

    public BoxStrut Margins { get; }

    public bool IsPushedByFloats { get; set; }

    // The free space above the child for annotations
    public LayoutUnit AnnotationSpace { get; set; }

    public InflowChildData(FlowOffset estimatedOffset, MarginStrut marginStrut, BoxStrut margins)
    {
        EstimatedOffset = estimatedOffset;
        MarginStrut = marginStrut;
        Margins = margins;
    }
}
