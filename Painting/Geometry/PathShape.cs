namespace HyperText.Painting.Geometry;

// The shape of a path if it is a simple one. Skia has better methods for these.
internal enum PathShape : byte
{
    Other,
    Rectangle,
    Ellipse,
}
