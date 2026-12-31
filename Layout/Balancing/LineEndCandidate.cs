namespace HyperText.Layout.Balancing;

// A possible end of a line in a paragraph. All positions are distances from the start of the
// paragraph, as if it were a single line.
internal readonly struct LineEndCandidate
{
    public LineEnd End { get; }

    // The position of the text after this place, if it is in the same line
    public float NextPosition { get; }

    // The end of the line if it ends here. Spaces do not count then, but a hyphen does.
    public float EndPosition { get; }

    // How bad this end is, apart from the length of the line
    public float Penalty { get; }

    public LineEndCandidate(LineEnd end, float nextPosition, float endPosition, float penalty = 0)
    {
        End = end;
        NextPosition = nextPosition;
        EndPosition = endPosition;
        Penalty = penalty;
    }
}
