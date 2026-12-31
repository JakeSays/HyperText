using System.Collections.Immutable;
using System.Drawing;

namespace HyperText.Layout.Images.Avif;

// Where the colors or the transparency of a picture come from: a single coded picture, or several
// ones
internal sealed class PictureSource
{
    public int Width { get; }

    public int Height { get; }

    public ImmutableArray<PictureTile> Tiles { get; }

    // How many tiles are beside each other, or null if the tiles do not form a grid
    public int? ColumnCount { get; }

    // The places of tiles that can cover each other, with the last one on top. The list is empty
    // for everything else.
    public ImmutableArray<Point> Places { get; }

    // The color of the parts that the tiles do not cover: red, green, blue and alpha, each with 16
    // bits
    public ImmutableArray<ushort> Background { get; }

    public bool IsSinglePicture => ColumnCount is null && Places.IsEmpty;

    public PictureSource(PictureTile tile)
    {
        Width = tile.Width;
        Height = tile.Height;
        Tiles = [tile];
        Places = [];
        Background = [];
    }

    public PictureSource(Size size, ImmutableArray<PictureTile> tiles, int columnCount)
    {
        Width = size.Width;
        Height = size.Height;
        Tiles = tiles;
        ColumnCount = columnCount;
        Places = [];
        Background = [];
    }

    public PictureSource(Size size, ImmutableArray<PictureTile> tiles, ImmutableArray<Point> places, ImmutableArray<ushort> background)
    {
        Width = size.Width;
        Height = size.Height;
        Tiles = tiles;
        Places = places;
        Background = background;
    }
}
