namespace Std.Html.Layout.Inline;

internal enum InlineItemKind : byte
{
    Text,

    // A line break, a tab, or another character with a special effect
    Control,

    // A box that behaves like a character, such as an image or an "inline-block".
    Atomic,

    // A block that interrupts an inline element and forms a line of its own.
    BlockInInline,
    OpenTag,
    CloseTag,
    Float,
    Absolute,
    ListMarker,

    // An invisible character that changes the direction of the text. It results from the style.
    BidiControl,
}
