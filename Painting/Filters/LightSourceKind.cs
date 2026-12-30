namespace HyperText.Painting.Filters;

internal enum LightSourceKind
{
    // The light comes from the same direction everywhere.
    Distant,

    // The light spreads from a place in all directions.
    Point,

    // The light has the shape of a cone.
    Spot,
}
