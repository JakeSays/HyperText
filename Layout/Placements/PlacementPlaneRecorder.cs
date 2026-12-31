using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Planes;

namespace HyperText.Layout.Placements;

// Collects the items on several planes in the same space, so that the order of drawing already
// contains the result of their depth.
internal sealed class PlacementPlaneRecorder : PlaneRecorder
{
    private readonly DrawingOrderList _list;
    private readonly List<CapturedItems> _contents = [];

    public PlacementPlaneRecorder(DrawingOrderList list, Matrix4x4 matrix, int maximumPlaneCount)
        : base(matrix, maximumPlaneCount)
    {
        _list = list;
        Start(matrix);
    }

    protected override bool SeparateContent()
    {
        var content = _list.EndCapture();
        if (content.Bounds is null)
        {
            return false;
        }

        _contents.Add(content);
        return true;
    }

    protected override void StartContent()
    {
        Start(Matrix);
    }

    protected override PaintRect Measure(int planeIndex)
    {
        return _list.Space.Units.ConvertBack(_contents[planeIndex].Bounds!.Value);
    }

    protected override void AddContent(int planeIndex, Matrix4x4 matrix, Vector2[]? corners)
    {
        var units = _list.Space.Units;
        _list.Save();
        if (corners is not null)
        {
            var path = PaintPath.CreateLines(corners, true);
            _list.Clip(new ClipShape(units.ConvertRect(path.FindBounds()), default, ShapePath.Create(path, units)));
        }

        _list.Transform(matrix);
        _list.Add(_contents[planeIndex]);
        _list.Restore();
    }

    private void Start(Matrix4x4 matrix)
    {
        var space = _list.Space;
        var planeMatrix = PlacementMatrix.Combine(space.Units.ConvertMatrix(matrix, space.Units), space.Matrix);
        _list.BeginCapture(new PlacementSpace(space.Units, planeMatrix));
    }
}
