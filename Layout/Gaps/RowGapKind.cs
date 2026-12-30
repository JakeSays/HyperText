namespace HyperText.Layout.Gaps;

// What ends the columns at a gap between two rows of them.
internal enum RowGapKind : byte
{
    // The next row follows. Only such a gap can contain a rule.
    Row,

    // An element with "column-span: all" starts here.
    SpannerStart,

    SpannerEnd,
}
