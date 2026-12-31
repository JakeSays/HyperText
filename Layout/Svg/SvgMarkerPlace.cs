using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Svg;

// A symbol at a corner of a line, such as an arrowhead
internal sealed class SvgMarkerPlace
{
    // The shapes of the symbol
    public SvgContainer Content { get; }

    // The scene of the document with the symbol, which can be another file
    public SvgScene Scene { get; }

    // From the coordinates of the symbol to those of the shape with the line
    public Matrix3x2 Transform { get; }

    // The visible area in the coordinates of the symbol, or null if the symbol does not have a
    // limit
    public PaintRect? Clip { get; }

    public SvgMarkerPlace(SvgContainer content, SvgScene scene, Matrix3x2 transform, PaintRect? clip)
    {
        Content = content;
        Scene = scene;
        Transform = transform;
        Clip = clip;
    }
}
