using Std.Html.Style;

namespace Std.Html.Layout.Inline;

// Where the next line starts, and what it needs to know about the lines before.
internal sealed class LineContinuation
{
    public InlinePosition Position { get; }

    // The style of the element at the end of the line before
    public ComputedStyle Style { get; }

    public bool IsAfterForcedBreak { get; }

    // Whether a line with content already precedes the next one.
    public bool IsPastFirstLine { get; }

    public LineContinuation(InlinePosition position, ComputedStyle style, bool isAfterForcedBreak, bool isPastFirstLine)
    {
        Position = position;
        Style = style;
        IsAfterForcedBreak = isAfterForcedBreak;
        IsPastFirstLine = isPastFirstLine;
    }
}
