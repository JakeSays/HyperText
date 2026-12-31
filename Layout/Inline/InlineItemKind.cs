namespace HyperText.Layout.Inline;

internal enum InlineItemKind : byte
{
    Text,

    // A line break, a tab, or another character with a special effect
    Control,

    // A box that behaves like a character, such as an image or an "inline-block".
    Atomic,

    // The box of a first letter with the property "initial-letter". The box does not have an
    // influence on the height of its line.
    InitialLetter,

    // A block that interrupts an inline element and forms a line of its own.
    BlockInInline,
    OpenTag,
    CloseTag,
    Float,
    Absolute,
    ListMarker,

    // An invisible character that changes the direction of the text. It results from the style.
    BidiControl,

    // The start and the end of a ruby column, which consists of base text and of its annotation.
    // Both are characters that isolate the direction of the text between them.
    OpenRubyColumn,
    CloseRubyColumn,

    // An empty item at both ends of the base text and of the annotation, so that neither of them is
    // ever empty
    RubyPlaceholder,
}
