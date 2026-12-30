using System;

namespace HyperText.Layout.Positions;

// A place in the text of a page. It is quick to compare, unlike a position in the document.
internal readonly struct PageTextPosition : IComparable<PageTextPosition>
{
    // The number of the part
    public int Part { get; }

    // The offset in the node of the part
    public int Offset { get; }

    public PageTextPosition(int part, int offset)
    {
        Part = part;
        Offset = offset;
    }

    public int CompareTo(PageTextPosition other)
    {
        return Part == other.Part
            ? Offset.CompareTo(other.Offset)
            : Part.CompareTo(other.Part);
    }
}
