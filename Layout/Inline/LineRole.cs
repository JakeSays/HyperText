namespace HyperText.Layout.Inline;

internal enum LineRole : byte
{
    // A line of a block
    Usual,

    // The base text of a ruby column, which is a line within another one
    RubyBase,

    // The annotation above or below such a text
    RubyAnnotation,
}
