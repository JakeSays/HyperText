using System.Numerics;

namespace HyperText.Painting.Pages;

// A place on a printed page that links in the same document lead to.
internal sealed class LinkTarget
{
    public string Name { get; }

    // The place in CSS pixels of the paper
    public Vector2 Point { get; }

    public LinkTarget(string name, Vector2 point)
    {
        Name = name;
        Point = point;
    }
}
