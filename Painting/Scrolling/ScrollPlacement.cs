namespace HyperText.Painting.Scrolling;

// Where something should be in the visible part of a box in one direction
internal enum ScrollPlacement
{
    // The content only moves if the user cannot see everything.
    Nearest,

    // The left or the upper edge
    Start,
    Center,

    // The right or the lower edge
    End,
}
