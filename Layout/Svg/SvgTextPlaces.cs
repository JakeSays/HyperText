using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.Svg;

namespace HyperText.Layout.Svg;

// The lists of places in the attributes of a "text" or "tspan" element. Each character uses up one
// number of each list.
internal sealed class SvgTextPlaces
{
    private readonly List<float> _x;
    private readonly List<float> _y;
    private readonly List<float> _offsetX;
    private readonly List<float> _offsetY;
    private readonly ImmutableArray<double> _rotations;
    private int _position;

    // Whether the element is in a "textPath" element.
    public bool IsOnPath { get; }

    public float? X => Find(_x);

    public float? Y => Find(_y);

    public float? OffsetX => Find(_offsetX);

    public float? OffsetY => Find(_offsetY);

    // The last rotation is for all characters after it.
    public float? Rotation
    {
        get
        {
            if (_rotations.IsEmpty)
            {
                return null;
            }

            // The last number counts for all further letters.
            var index = int.Min(_position, _rotations.Length - 1);
            return (float)_rotations[index];
        }
    }

    public SvgTextPlaces(SvgLengthReader reader, SvgElement element, bool isOnPath)
    {
        IsOnPath = isOnPath;
        _x = reader.ReadList("x", SvgAxis.Horizontal);
        _y = reader.ReadList("y", SvgAxis.Vertical);
        _offsetX = reader.ReadList("dx", SvgAxis.Horizontal);
        _offsetY = reader.ReadList("dy", SvgAxis.Vertical);
        _rotations = element is SvgTextPositioningElement { Rotations: var rotations }
            ? rotations
            : [];
    }

    public void Advance()
    {
        _position++;
    }

    private float? Find(List<float> values)
    {
        return _position < values.Count
            ? values[_position]
            : null;
    }
}
