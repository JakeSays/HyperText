namespace Std.Html.Layout.Inline;

internal enum InlineTextKind : byte
{
    Normal,
    ForcedBreak,

    // A tab, or an invisible character that influences the line breaks
    FlowControl,

    // The bullet of a list, which the painter draws without a font
    SymbolMarker,
}
