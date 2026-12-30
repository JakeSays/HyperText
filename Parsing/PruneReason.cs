namespace HyperText.Parsing;

// The point in a search at which the scores are updated and hopeless candidates are removed.
internal enum PruneReason
{
    Usual,

    // After the part of a text in which seven-bit encodings are possible.
    SlowPartEnd,
    TextEnd,
}
