using System.Collections.Immutable;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Limits the next steps to the area inside of any of the paths.
internal sealed class PathClipStep : PaintStep
{
    public ImmutableArray<PaintPath> Paths { get; }

    public PathClipStep(ImmutableArray<PaintPath> paths)
    {
        Paths = paths;
    }
}
