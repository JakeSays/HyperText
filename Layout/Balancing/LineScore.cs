namespace HyperText.Layout.Balancing;

// The best way to divide a paragraph into lines, up to one of the possible line ends.
internal readonly struct LineScore
{
    // The sum of everything that is bad about the lines, so that zero is the best
    public float Score { get; }

    // The candidate where the last of these lines starts
    public int Previous { get; }

    public int LineCount { get; }

    public LineScore(float score, int previous, int lineCount)
    {
        Score = score;
        Previous = previous;
        LineCount = lineCount;
    }
}
