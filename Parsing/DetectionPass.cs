namespace HyperText.Parsing;

// The reason why the detector looks at a text.
internal enum DetectionPass
{
    First,

    // Again with all text in tags, because nothing else had an interesting byte.
    WithTags,

    // Only the second half of the rest, because the first pass did not have a clear result.
    Middle,
}
