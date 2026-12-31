using HyperText.Layout.Fragmentation;
using HyperText.Layout.Ruby;
using HyperText.Style;

namespace HyperText.Layout.Inline;

// Where the next line starts, and what it needs to know about the lines before. The next line can
// also be on another page.
internal sealed class LineContinuation : BreakToken
{
    public InlinePosition Position { get; }

    // The style of the element at the end of the line before
    public ComputedStyle Style { get; }

    public bool IsAfterForcedBreak { get; }

    // Whether a line with content already precedes the next one.
    public bool IsPastFirstLine { get; }

    // Where a floating box or a block in an inline element continues, or null for text
    public BlockBreakToken? BlockToken { get; }

    // Whether only the box continues here. The text around it goes on somewhere else.
    public override bool IsInParallelFlow { get; }

    // The ruby column that continues in the next line, or null
    public RubyContinuation? Ruby { get; }

    public LineContinuation(
        InlinePosition position,
        ComputedStyle style,
        bool isAfterForcedBreak,
        bool isPastFirstLine,
        BlockBreakToken? blockToken = null,
        RubyContinuation? ruby = null)
    {
        Ruby = ruby;
        Position = position;
        Style = style;
        IsAfterForcedBreak = isAfterForcedBreak;
        IsPastFirstLine = isPastFirstLine;
        BlockToken = blockToken;
    }

    // A box that continues while the text around it goes on
    public LineContinuation(InlinePosition position, ComputedStyle style, BlockBreakToken blockToken)
    {
        Position = position;
        Style = style;
        BlockToken = blockToken;
        IsInParallelFlow = true;
    }
}
