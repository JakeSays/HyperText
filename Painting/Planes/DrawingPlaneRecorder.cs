using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Planes;
using HyperText.Painting.Display;

namespace HyperText.Painting.Planes;

// Collects the steps of a display list that belong to several planes in the same space.
internal sealed class DrawingPlaneRecorder : PlaneRecorder
{
    private readonly DisplayListBuilder _list;
    private readonly List<DisplayList> _contents = [];
    private DisplayListMark _start;

    public DrawingPlaneRecorder(DisplayListBuilder list, Matrix4x4 matrix, int maximumPlaneCount)
        : base(matrix, maximumPlaneCount)
    {
        _list = list;
        _start = list.Mark();
    }

    protected override bool SeparateContent()
    {
        var content = _list.Cut(_start);
        if (content.Entries.IsEmpty)
        {
            return false;
        }

        _contents.Add(content);
        return true;
    }

    protected override void StartContent()
    {
        _start = _list.Mark();
    }

    protected override PaintRect Measure(int planeIndex)
    {
        return DisplayListMeasurer.Measure(_contents[planeIndex]);
    }

    protected override void AddContent(int planeIndex, Matrix4x4 matrix, Vector2[]? corners)
    {
        var content = _contents[planeIndex];
        if (corners is not null && !_list.AllowsCopy(content))
        {
            return;
        }

        _list.Save();
        if (corners is not null)
        {
            _list.ClipPolygon(corners, false);
        }

        _list.Transform(matrix);
        _list.Add(content);
        _list.Restore();
    }
}
