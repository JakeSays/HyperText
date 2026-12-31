namespace HyperText.Layout.Decorations;

// The place of a text in a series of texts that have the same line below, above or through them.
// The series can go on in the next lines.
internal readonly struct DecoratedPart
{
    // The length of the texts of the series before and after this one
    public float Before { get; }

    public float After { get; }

    public DecoratedPart(float before, float after)
    {
        Before = before;
        After = after;
    }
}
