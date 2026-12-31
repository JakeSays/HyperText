using HyperText.Layout.Geometry;

namespace HyperText.Painting.Display;

// The area of a link. It is not visible, and only a PDF file has a use for it.
internal sealed class LinkStep : PaintStep
{
    public PaintRect Area { get; }

    // The complete URI, or the name of a place in the same document
    public string Uri { get; }

    public bool IsInner { get; }

    public LinkStep(PaintRect area, string uri, bool isInner)
    {
        Area = area;
        Uri = uri;
        IsInner = isInner;
    }
}
