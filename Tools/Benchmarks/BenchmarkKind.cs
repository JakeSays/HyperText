namespace HyperText.Benchmarks;

// What to measure
internal enum BenchmarkKind
{
    // Operations on the trees of all messages together
    Trees,

    // The stages between a message and its first picture
    Pages,

    // The time between an input of the user and the next picture
    Typing,
}
