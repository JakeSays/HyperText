using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Filters;

// Fills the area with random patterns, which look like clouds or marble.
internal sealed class TurbulenceFilter : PaintFilter
{
    public Vector2 Frequency { get; }

    public int OctaveCount { get; }

    public float Seed { get; }

    public bool IsFractalNoise { get; }

    // The size of a tile whose edges fit together, or null
    public Vector2? TileSize { get; }

    public TurbulenceFilter(Vector2 frequency, int octaveCount, float seed, bool isFractalNoise, Vector2? tileSize, PaintRect? area)
        : base([], area, true)
    {
        Frequency = frequency;
        OctaveCount = octaveCount;
        Seed = seed;
        IsFractalNoise = isFractalNoise;
        TileSize = tileSize;
    }
}
