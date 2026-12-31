using System.Collections.Generic;
using HyperText.Css.Properties;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Inline;

// The lines of a block in columns. Each attempt to find the right height of the columns needs
// another layout of the block, and nested columns multiply these attempts. A line of text stays the
// same in all of them.
internal sealed class LineCache
{
    private readonly Dictionary<InlinePosition, KnownLine> _lines = [];

    // All lines belong to one layout of the page, and to one width.
    private int _layoutNumber;
    private CssWritingDirection _direction;
    private LayoutUnit _lineOffset;
    private LogicalSize _availableSize;
    private LogicalSize _percentageSize;

    // Returns null if the line that starts there is not known.
    public KnownLine? Find(LineContinuation start, ConstraintSpace space, int layoutNumber)
    {
        if (!HasLinesFor(space, layoutNumber))
        {
            return null;
        }

        return _lines.GetValueOrDefault(start.Position) is { } line && line.Start.IsEqual(start)
            ? line
            : null;
    }

    public void Add(LineContinuation start, LayoutResult result)
    {
        var space = result.Space;
        if (!HasLinesFor(space, result.LayoutNumber))
        {
            _lines.Clear();
            _layoutNumber = result.LayoutNumber;
            _direction = space.Direction;
            _lineOffset = space.FlowOffset.Line;
            _availableSize = space.AvailableSize;
            _percentageSize = space.PercentageSize;
        }

        _lines[start.Position] = new KnownLine(new LineStart(start, true), (LineFragment)result.Fragment, result.LineOffset);
    }

    private bool HasLinesFor(ConstraintSpace space, int layoutNumber)
    {
        return _layoutNumber == layoutNumber
            && _direction == space.Direction
            && _lineOffset == space.FlowOffset.Line
            && _availableSize == space.AvailableSize
            && _percentageSize == space.PercentageSize;
    }
}
