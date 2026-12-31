using HyperText.Css;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// Content with "vertical-align: top", "bottom", "text-top" or "text-bottom". It gets its place at
// the end of the element around it.
internal readonly struct PendingContent
{
    // The parts of the line
    public int Start { get; }

    public int End { get; }

    public LineMetrics Metrics { get; }

    public CssValueKeyword Alignment { get; }

    public PendingContent(int start, int end, LineMetrics metrics, CssValueKeyword alignment)
    {
        Start = start;
        End = end;
        Metrics = metrics.IsEmpty
            ? default
            : metrics;
        Alignment = alignment;
    }
}
