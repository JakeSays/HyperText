using HyperText.Layout.Geometry;

namespace HyperText.Layout.Blocks;

// Where the next child of a block starts, after all children so far.
internal readonly struct InflowPosition
{
    // The end of the last child, from the start of the block
    public LayoutUnit BlockOffset { get; }

    // The margins after the last child. They can still collapse with those of the next one.
    public MarginStrut MarginStrut { get; }

    // Whether the last child is empty, and the property "clear" moved the child or an empty one
    // before it.
    public bool HadSelfCollapsingClearance { get; }

    // The free space at the end of the last line that annotations of the next line can use, or the
    // height of the annotations below the last line as a negative number.
    public LayoutUnit AnnotationSpace { get; }

    // The same space if the last child is a block, but never a negative number
    public LayoutUnit SiblingAnnotationSpace { get; }

    public InflowPosition(
        LayoutUnit blockOffset,
        MarginStrut marginStrut,
        bool hadSelfCollapsingClearance,
        LayoutUnit annotationSpace = default,
        LayoutUnit siblingAnnotationSpace = default)
    {
        BlockOffset = blockOffset;
        MarginStrut = marginStrut;
        HadSelfCollapsingClearance = hadSelfCollapsingClearance;
        AnnotationSpace = annotationSpace;
        SiblingAnnotationSpace = siblingAnnotationSpace;
    }

    // The position after the same child, but at another place.
    public InflowPosition MoveTo(LayoutUnit blockOffset, MarginStrut marginStrut)
    {
        return new InflowPosition(blockOffset, marginStrut, HadSelfCollapsingClearance, AnnotationSpace, SiblingAnnotationSpace);
    }
}
