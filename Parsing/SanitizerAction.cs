namespace HyperText.Parsing;

// The effect of a sanitizer on a node.
internal enum SanitizerAction
{
    Keep,

    // The node disappears together with its content.
    Drop,

    // The node disappears, and its content goes to its place.
    Replace,
}
