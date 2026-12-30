namespace HyperText.Painting.Planes;

// Where a polygon is, seen from another plane
internal enum PlaneSide : byte
{
    // On the plane
    Same,
    Front,
    Back,

    // The plane cuts the polygon.
    Both,
}
