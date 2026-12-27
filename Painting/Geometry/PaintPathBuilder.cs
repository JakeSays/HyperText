using System.Collections.Generic;
using System.Numerics;

namespace Std.Html.Painting.Geometry;

// Collects the parts of a path.
internal sealed class PaintPathBuilder
{
    private readonly List<PathCommand> _commands = [];
    private readonly List<Vector2> _points = [];

    public void Add(PaintPath path)
    {
        _commands.AddRange(path.Commands);
        _points.AddRange(path.Points);
    }

    public void MoveTo(Vector2 point)
    {
        _commands.Add(PathCommand.Move);
        _points.Add(point);
    }

    public void LineTo(Vector2 point)
    {
        _commands.Add(PathCommand.Line);
        _points.Add(point);
    }

    // A quarter of an ellipse. The corner is where the lines at both ends would meet.
    public void ArcTo(Vector2 corner, Vector2 end)
    {
        _commands.Add(PathCommand.Arc);
        _points.Add(corner);
        _points.Add(end);
    }

    public void Close()
    {
        _commands.Add(PathCommand.Close);
    }

    public PaintPath Build()
    {
        return PaintPath.Create([.. _commands], [.. _points]);
    }
}
