using System.Collections.Immutable;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;

namespace HyperText.Painting.Pages;

// A finished page. Every thread can draw it, because it never changes.
internal sealed class PrintedPage
{
    // The size of the paper in CSS pixels
    public PhysicalSize Size { get; }

    // Everything on the page in the coordinates of the paper. The color of the paper is not a part
    // of it.
    public DisplayList DisplayList { get; }

    // The places that links in the same document lead to
    public ImmutableArray<LinkTarget> LinkTargets { get; }

    public PrintedPage(PhysicalSize size, DisplayList displayList, ImmutableArray<LinkTarget> linkTargets)
    {
        Size = size;
        DisplayList = displayList;
        LinkTargets = linkTargets;
    }
}
