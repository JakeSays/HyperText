using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Linq;

namespace HyperText.Layout.Images.Avif;

// Chooses the picture or animation to display in an AVIF file, and finds everything that belongs to
// it.
internal sealed class PictureFinder
{
    private readonly ReadOnlyMemory<byte> _file;
    private readonly AvifFile _content;

    // No picture can be larger than this. The tiles and the coded data of a picture have the same
    // limit, because they can use the same part of a small file many times.
    private readonly long _maximumPixelCount;

    // The coded pictures, or null for those that are not suitable
    private readonly Dictionary<uint, PictureTile?> _tiles = [];

    // The transparency of other items
    private readonly Dictionary<uint, FileItem> _alphaItems = [];

    private PictureFinder(ReadOnlyMemory<byte> file, AvifFile content, long maximumPixelCount)
    {
        _file = file;
        _content = content;
        _maximumPixelCount = maximumPixelCount;
        foreach (var item in content.Items.Values)
        {
            if (item.IsPicture && item.Properties.IsAlpha && !item.IsThumbnail)
            {
                foreach (var id in item.MainIds)
                {
                    _alphaItems.TryAdd(id, item);
                }
            }
        }
    }

    // The result is null if there is nothing that we can display.
    public static AvifPicture? Find(ReadOnlyMemory<byte> file, AvifFile content, long maximumPixelCount)
    {
        var finder = new PictureFinder(file, content, maximumPixelCount);
        return content.PrefersTracks
            ? finder.FindAnimation()
            : finder.FindPicture();
    }

    private AvifPicture? FindAnimation()
    {
        if (_content.Tracks.Find(static track => track.IsMain) is not { } track || !IsSizeAllowed(track.Width, track.Height))
        {
            return null;
        }

        // The pictures only belong together if there are equally many of them.
        var alpha = _content.Tracks.Find(other => other.IsAlpha(track));
        if (alpha is not null && alpha.Samples.Length != track.Samples.Length)
        {
            return null;
        }

        var alphaSource = alpha is null
            ? null
            : CreateSource(alpha);
        return new AvifPicture(
            CreateSource(track),
            alphaSource,
            alpha is not null && track.PremultipliedId == alpha.Id,
            track.Properties.Colors,
            track.Properties.ColorProfile,
            track.Properties.PeakBrightness,
            null,
            [track.Properties],
            track.Durations,
            track.LoopCount);
    }

    private static PictureSource CreateSource(FileTrack track)
    {
        return new PictureSource(new PictureTile(track.Width, track.Height, track.Samples, 0, null));
    }

    private AvifPicture? FindPicture()
    {
        if (FindPrimaryItem() is not { } primaryItem)
        {
            return null;
        }

        var mainItem = primaryItem.Type is FourCharacterCode.ToneMap
            ? _content.Items[primaryItem.SourceIds[0]]
            : primaryItem;
        if (FindTransformations(mainItem) is not { } chain)
        {
            return null;
        }

        var item = chain[0];
        if (CreateSource(item) is not { } colors)
        {
            return null;
        }

        // The transparency either belongs to the whole picture or to each of its tiles.
        var alphaItem = _alphaItems.GetValueOrDefault(item.Id);
        var alpha = alphaItem is null
            ? FindTileAlpha(item, colors)
            : CreateSource(alphaItem);
        if (alpha is null && alphaItem is not null)
        {
            // An opaque picture could look completely different.
            return null;
        }

        var sources = FindSources(item);
        return new AvifPicture(
            colors,
            alpha,
            alphaItem is not null && item.PremultipliedIds.Contains(alphaItem.Id),
            item.Properties.Colors ?? sources.Find(static source => source.Properties.Colors is not null)?.Properties.Colors,
            item.Properties.ColorProfile ?? sources.Find(static source => source.Properties.ColorProfile is not null)?.Properties.ColorProfile,
            item.Properties.PeakBrightness,
            FindGainMap(primaryItem),
            [.. chain.Select(static part => part.Properties)],
            [],
            null);
    }

    // Some files contain the picture in several formats, with the best one first.
    private FileItem? FindPrimaryItem()
    {
        var id = _content.PrimaryId;
        var alternatives = _content.Alternatives.Find(ids => ids.Contains(id));
        var candidates = alternatives.IsDefault
            ? [id]
            : alternatives;
        foreach (var candidate in candidates)
        {
            if (_content.Items.TryGetValue(candidate, out var item)
                && (item.IsPicture || IsToneMap(item))
                && (candidate == id || !item.IsThumbnail))
            {
                return item;
            }
        }

        return null;
    }

    // Whether the item consists of a picture and a gain map that we can read
    private bool IsToneMap(FileItem item)
    {
        return item.Type is FourCharacterCode.ToneMap
            && _content.HasToneMapBrand
            && !item.HasUnknownFeature
            && item.SourceIds.Count == 2
            && FindSources(item) is [{ IsPicture: true }, { IsPicture: true }]
            && ReadGainMap(item) is not null;
    }

    private GainMap? ReadGainMap(FileItem item)
    {
        if (item.Data.Count == 0)
        {
            return null;
        }

        var reader = new BoxReader(_file.Span, item.Data[0]);
        if (!_content.IsMinimized)
        {
            reader.SkipReserved(sizeof(byte));
        }

        return GainMap.Read(reader);
    }

    // The result is null if the picture does not need a gain map on a usual screen.
    private GainMapPicture? FindGainMap(FileItem item)
    {
        if (item.Type is not FourCharacterCode.ToneMap || ReadGainMap(item) is not { HasBrightBase: true } map)
        {
            return null;
        }

        var mapItem = _content.Items[item.SourceIds[1]];
        return CreateSource(mapItem) is { } source
            ? new GainMapPicture(map, source, mapItem.Properties.Colors, item.Properties)
            : null;
    }

    // An item of the kind "identity" only transforms another one. The result starts with the
    // picture itself and is null if the file is damaged.
    private List<FileItem>? FindTransformations(FileItem item)
    {
        const int MaximumCount = 32;
        var chain = new List<FileItem> { item };
        while (chain[^1].Type is FourCharacterCode.Identity)
        {
            if (chain.Count > MaximumCount
                || chain[^1].SourceIds is not [var id]
                || !_content.Items.TryGetValue(id, out var source)
                || !source.IsPicture)
            {
                return null;
            }

            chain.Add(source);
        }

        chain.Reverse();
        return chain;
    }

    // The items that this one consists of. The result only contains existing items.
    private List<FileItem> FindSources(FileItem item)
    {
        var sources = new List<FileItem>(item.SourceIds.Count);
        foreach (var id in item.SourceIds)
        {
            if (_content.Items.TryGetValue(id, out var source))
            {
                sources.Add(source);
            }
        }

        return sources;
    }

    // The result is null if the picture is not a grid, or if a tile does not have transparency.
    private PictureSource? FindTileAlpha(FileItem item, PictureSource colors)
    {
        if (colors.ColumnCount is not { } columnCount)
        {
            return null;
        }

        var tiles = ImmutableArray.CreateBuilder<PictureTile>(colors.Tiles.Length);
        foreach (var id in item.SourceIds)
        {
            if (!_alphaItems.TryGetValue(id, out var tileItem) || FindTile(tileItem) is not { } tile)
            {
                return null;
            }

            tiles.Add(tile);
        }

        return CreateGrid(new Size(colors.Width, colors.Height), tiles.ToImmutable(), columnCount);
    }

    private PictureSource? CreateSource(FileItem item)
    {
        return item.Type switch
        {
            FourCharacterCode.CodedPicture => FindTile(item) is { } tile
                ? new PictureSource(tile)
                : null,
            FourCharacterCode.Grid => ReadGrid(item),
            FourCharacterCode.Overlay => ReadOverlay(item),
            _ => null,
        };
    }

    private PictureTile? FindTile(FileItem item)
    {
        if (!_tiles.TryGetValue(item.Id, out var tile))
        {
            tile = CreateTile(item);
            _tiles.Add(item.Id, tile);
        }

        return tile;
    }

    private PictureTile? CreateTile(FileItem item)
    {
        var properties = item.Properties;
        var isSuitable = item.IsPicture
            && item.Type is FourCharacterCode.CodedPicture
            && properties.Layout is not null
            && FindLength(item.Data) <= _file.Length
            && IsSizeAllowed(properties.Width, properties.Height);
        return isSuitable
            ? new PictureTile(
                properties.Width,
                properties.Height,
                [new PictureSample([.. SelectLayers(item)], true)],
                properties.OperatingPoint,
                properties.Layer)
            : null;
    }

    private static long FindLength(IEnumerable<Range> data)
    {
        return data.Sum(static range => (long)range.End.Value - range.Start.Value);
    }

    // If the author chose a layer, the data of the ones after it are not necessary.
    private static List<Range> SelectLayers(FileItem item)
    {
        var sizes = item.Properties.LayerSizes;
        if (item.Properties.Layer is not { } layer || layer >= sizes.Length)
        {
            return item.Data;
        }

        var remainingLength = 0L;
        for (var i = 0; i <= layer; i++)
        {
            if (sizes[i] == 0)
            {
                // The last layer does not have a length.
                return item.Data;
            }

            remainingLength += sizes[i];
        }

        var data = new List<Range>();
        foreach (var range in item.Data)
        {
            var start = range.Start.Value;
            var length = (int)Math.Min(range.End.Value - start, remainingLength);
            if (length > 0)
            {
                data.Add(start..(start + length));
                remainingLength -= length;
            }
        }

        return data;
    }

    // The data of this kind of item are the numbers of rows and columns, and the size of the whole
    // picture.
    private PictureSource? ReadGrid(FileItem item)
    {
        var reader = new BoxReader(_file.Span, item.Data[0]);
        reader.RejectIf(reader.ReadByte() != 0);
        var sizeLength = ReadSizeLength(ref reader);
        var rowCount = reader.ReadByte() + 1;
        var columnCount = reader.ReadByte() + 1;
        var size = ReadSize(ref reader, sizeLength);
        return !reader.IsDamaged && FindTiles(item) is { } tiles && tiles.Length == rowCount * columnCount
            ? CreateGrid(size, tiles, columnCount)
            : null;
    }

    // The tiles have to cover the whole picture, and each of them needs a visible part.
    private PictureSource? CreateGrid(Size size, ImmutableArray<PictureTile> tiles, int columnCount)
    {
        if (!IsSizeAllowed(size.Width, size.Height) || tiles.IsEmpty || tiles.Length % columnCount != 0)
        {
            return null;
        }

        var width = (long)tiles[0].Width;
        var height = (long)tiles[0].Height;
        var rowCount = tiles.Length / columnCount;
        var isSuitable = tiles.All(tile => tile.Width == width && tile.Height == height)
            && width * columnCount >= size.Width
            && height * rowCount >= size.Height
            && width * (columnCount - 1) < size.Width
            && height * (rowCount - 1) < size.Height;
        return isSuitable
            ? new PictureSource(size, tiles, columnCount)
            : null;
    }

    // The data of this kind of item are the background, the size of the whole picture and the
    // places of the others.
    private PictureSource? ReadOverlay(FileItem item)
    {
        const int ColorCount = 4;
        var reader = new BoxReader(_file.Span, item.Data[0]);
        reader.RejectIf(reader.ReadByte() != 0);
        var sizeLength = ReadSizeLength(ref reader);
        var background = ImmutableArray.CreateBuilder<ushort>(ColorCount);
        for (var i = 0; i < ColorCount; i++)
        {
            background.Add(reader.ReadUInt16());
        }

        var size = ReadSize(ref reader, sizeLength);
        if (reader.IsDamaged || !IsSizeAllowed(size.Width, size.Height) || FindTiles(item) is not { Length: > 0 } tiles)
        {
            return null;
        }

        var places = ImmutableArray.CreateBuilder<Point>(tiles.Length);
        while (places.Count < tiles.Length)
        {
            var left = ReadPlace(ref reader, sizeLength);
            places.Add(new Point(left, ReadPlace(ref reader, sizeLength)));
        }

        var pixelCount = tiles.Sum(static tile => (long)tile.Width * tile.Height);
        return reader.IsDamaged || pixelCount > _maximumPixelCount
            ? null
            : new PictureSource(size, tiles, places.MoveToImmutable(), background.MoveToImmutable());
    }

    // The result is null if one of the tiles is missing.
    private ImmutableArray<PictureTile>? FindTiles(FileItem item)
    {
        var tiles = ImmutableArray.CreateBuilder<PictureTile>(item.SourceIds.Count);
        var length = 0L;
        foreach (var source in FindSources(item))
        {
            if (FindTile(source) is not { } tile)
            {
                return null;
            }

            tiles.Add(tile);
            length += FindLength(source.Data);
            if (length > Math.Max(_maximumPixelCount, _file.Length))
            {
                return null;
            }
        }

        return tiles.Count == item.SourceIds.Count
            ? tiles.MoveToImmutable()
            : null;
    }

    private static int ReadSizeLength(ref BoxReader reader)
    {
        return (reader.ReadByte() & 1) != 0
            ? sizeof(uint)
            : sizeof(ushort);
    }

    private static Size ReadSize(ref BoxReader reader, int length)
    {
        var width = reader.ReadNumber(length);
        var height = reader.ReadNumber(length);
        reader.RejectIf(width > int.MaxValue || height > int.MaxValue);
        return reader.IsDamaged
            ? default
            : new Size((int)width, (int)height);
    }

    private static int ReadPlace(ref BoxReader reader, int length)
    {
        return length == sizeof(uint)
            ? (int)reader.ReadUInt32()
            : (short)reader.ReadUInt16();
    }

    private bool IsSizeAllowed(int width, int height)
    {
        return width > 0 && height > 0 && (long)width * height <= _maximumPixelCount;
    }
}
