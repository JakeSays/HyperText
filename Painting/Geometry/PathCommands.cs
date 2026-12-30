using System;

namespace HyperText.Painting.Geometry;

internal static class PathCommands
{
    public static int GetPointCount(PathCommand command)
    {
        return command switch
        {
            PathCommand.Move => 1,
            PathCommand.Line => 1,
            PathCommand.Curve => 3,
            PathCommand.Arc => 2,
            PathCommand.Close => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, "The command is not defined."),
        };
    }
}
