namespace HyperText.Painting.Boxes;

// How to keep the background from shining through at the outside of round corners. Both have soft edges there, so a little of
// the color below would remain visible.
internal enum BleedAvoidance : byte
{
    None,

    // The background is a little smaller, because the border covers its edge.
    ShrinkBackground,

    // The clipping of the content already does it.
    ClipOnly,

    // The background and the border are on a layer, and the shape of the box cuts both of them.
    ClipLayer,
}
