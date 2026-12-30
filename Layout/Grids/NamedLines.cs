using System;
using System.Collections.Generic;

namespace HyperText.Layout.Grids;

// The lines of a grid that have a name.
internal sealed class NamedLines
{
    public static readonly NamedLines Empty = new();

    private readonly Dictionary<string, LineSet> _lines = new(StringComparer.Ordinal);

    public void Add(string name, LineSeries series)
    {
        if (!_lines.TryGetValue(name, out var lines))
        {
            lines = new LineSet();
            _lines.Add(name, lines);
        }

        lines.Add(series);
    }

    public LineSet? Find(string name)
    {
        return _lines.GetValueOrDefault(name);
    }
}
