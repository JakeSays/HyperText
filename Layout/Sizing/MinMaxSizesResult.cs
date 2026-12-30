using HyperText.Layout.Geometry;

namespace HyperText.Layout.Sizing;

// The smallest and the largest useful width of a box.
internal readonly struct MinMaxSizesResult
{
    public MinMaxSizes Sizes { get; }

    // Whether the sizes can change with the height of the container.
    public bool DependsOnBlockConstraints { get; }

    // Whether the sizes result from the height of the box and its aspect ratio.
    public bool HasAppliedAspectRatio { get; }

    public MinMaxSizesResult(MinMaxSizes sizes, bool dependsOnBlockConstraints = false, bool hasAppliedAspectRatio = false)
    {
        Sizes = sizes;
        DependsOnBlockConstraints = dependsOnBlockConstraints;
        HasAppliedAspectRatio = hasAppliedAspectRatio;
    }
}
