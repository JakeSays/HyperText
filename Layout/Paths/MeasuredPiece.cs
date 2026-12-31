namespace HyperText.Layout.Paths;

// A piece of a segment that is nearly straight
internal readonly struct MeasuredPiece
{
    // The distance between the start of the path and the end of the piece
    public float Distance { get; }

    // The number of the segment
    public int Segment { get; }

    // The position on the segment where the piece ends, between zero and one
    public float Position { get; }

    public MeasuredPiece(float distance, int segment, float position)
    {
        Distance = distance;
        Segment = segment;
        Position = position;
    }
}
