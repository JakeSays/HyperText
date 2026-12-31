using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Layout.Images.Avif;

// Reads the structure of an AVIF file, but not the pictures in it.
internal ref struct AvifFileReader
{
    private readonly ReadOnlySpan<byte> _file;
    private readonly AvifFile _result = new();

    // Where the properties are that the items share, in the order of their numbers
    private readonly List<FileBox> _properties = [];

    // The place for data that are inside of the description
    private Range? _itemData;
    private bool _isDamaged;

    private AvifFileReader(ReadOnlySpan<byte> file)
    {
        _file = file;
    }

    // Whether the start of the file has one of the names for this format
    public static bool IsAvif(ReadOnlySpan<byte> file)
    {
        const int NameLength = sizeof(int);
        const int MinimumLength = 4 * NameLength;
        const int MaximumBrandCount = 32;
        if (file.Length < MinimumLength || ReadCode(file[NameLength..]) is not FourCharacterCode.FileType)
        {
            return false;
        }

        // The list also contains the version, which is not a brand but never looks like one of
        // them.
        var length = Math.Clamp(BinaryPrimitives.ReadInt32BigEndian(file), MinimumLength, Math.Min(file.Length, MinimumLength + (MaximumBrandCount * NameLength)));
        for (var i = 2 * NameLength; i + NameLength <= length; i += NameLength)
        {
            if (ReadCode(file[i..]) is FourCharacterCode.PictureBrand or FourCharacterCode.AnimationBrand)
            {
                return true;
            }
        }

        return false;
    }

    // The result is null if the file is damaged.
    public static AvifFile? Read(ReadOnlySpan<byte> file)
    {
        var reader = new AvifFileReader(file);
        reader.ReadFile();
        return reader._isDamaged
            ? null
            : reader._result;
    }

    private static FourCharacterCode ReadCode(ReadOnlySpan<byte> file)
    {
        return (FourCharacterCode)BinaryPrimitives.ReadInt32BigEndian(file);
    }

    private void ReadFile()
    {
        var reader = new BoxReader(_file, ..);
        var brand = FourCharacterCode.None;
        while (reader.HasMore && !_isDamaged)
        {
            var box = reader.ReadBox();
            switch (box.Type)
            {
                case FourCharacterCode.FileType:
                    brand = ReadBrands(reader.CreateReader(box));
                    break;
                case FourCharacterCode.Meta:
                    ReadMeta(reader.CreateReader(box));
                    break;
                case FourCharacterCode.Movie:
                    ReadMovie(reader.CreateReader(box));
                    break;
                case FourCharacterCode.Minimized:
                    _isDamaged = !MinimizedFileReader.Read(reader.CreateReader(box), _result);
                    break;
                default:
                    // Pictures are in other boxes, but the description contains their places. A
                    // damaged box at the end can still contain enough of them.
                    break;
            }
        }

        _result.PrefersTracks = brand switch
        {
            FourCharacterCode.AnimationBrand => true,
            FourCharacterCode.PictureBrand => false,
            _ => _result.Tracks.Count > 0,
        };
    }

    // Returns the most important brand.
    private readonly FourCharacterCode ReadBrands(BoxReader reader)
    {
        var brand = reader.ReadCode();

        // The list also contains the version, which never looks like a brand.
        while (reader.HasMore && !_result.HasToneMapBrand)
        {
            _result.HasToneMapBrand = reader.ReadCode() is FourCharacterCode.ToneMap;
        }

        return brand;
    }

    private void ReadMovie(BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            if (box.Type is not FourCharacterCode.Track)
            {
                continue;
            }

            if (TrackReader.Read(_file, box) is { } track)
            {
                _result.Tracks.Add(track);
            }
            else
            {
                _isDamaged = true;
            }
        }

        Finish(reader);
    }

    private void ReadMeta(BoxReader reader)
    {
        // The boxes refer to each other, but they can have any order.
        reader.ReadFirstVersion();
        var start = reader;
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            var content = reader.CreateReader(box);
            switch (box.Type)
            {
                case FourCharacterCode.PrimaryItem:
                    _result.PrimaryId = ReadId(ref content, content.ReadVersion(out _) > 0);
                    break;
                case FourCharacterCode.ItemInformation:
                    ReadInformation(ref content);
                    break;
                case FourCharacterCode.ItemReferences:
                    ReadReferences(ref content);
                    break;
                case FourCharacterCode.ItemData:
                    _itemData = box.Content;
                    break;
                case FourCharacterCode.ItemProperties:
                    ReadProperties(ref content);
                    break;
                case FourCharacterCode.Groups:
                    ReadGroups(ref content);
                    break;
                default:
                    // The rest does not matter for the picture.
                    break;
            }

            Finish(content);
        }

        Finish(reader);
        while (start.HasMore)
        {
            var box = start.ReadBox();
            if (box.Type is FourCharacterCode.ItemLocation)
            {
                var content = start.CreateReader(box);
                ReadLocations(ref content);
                Finish(content);
            }
        }
    }

    // Newer versions of the boxes have more than 65,535 items.
    private static uint ReadId(ref BoxReader reader, bool isLarge)
    {
        return isLarge
            ? reader.ReadUInt32()
            : reader.ReadUInt16();
    }

    private readonly void ReadInformation(ref BoxReader reader)
    {
        const int LargeIdVersion = 3;
        ReadId(ref reader, reader.ReadVersion(out _) > 0);
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            if (box.Type is not FourCharacterCode.ItemEntry)
            {
                continue;
            }

            var content = reader.CreateReader(box);
            var version = content.ReadVersion(out _);
            var id = ReadId(ref content, version >= LargeIdVersion);
            content.Skip(sizeof(ushort));
            var type = content.ReadCode();
            reader.RejectIf(content.IsDamaged || version < LargeIdVersion - 1);
            _result.GetItem(id).Type = type;
        }
    }

    private void ReadLocations(ref BoxReader reader)
    {
        const int SizeBits = 4;
        const int MaximumVersion = 2;
        const int PlaceBits = 4;
        const int ReservedBits = 12;
        var version = reader.ReadVersion(out _);
        reader.RejectIf(version > MaximumVersion);
        var offsetSize = (int)reader.ReadBits(SizeBits);
        var lengthSize = (int)reader.ReadBits(SizeBits);
        var baseSize = (int)reader.ReadBits(SizeBits);
        var indexSize = (int)reader.ReadBits(SizeBits);
        reader.RejectIf(Math.Max(Math.Max(offsetSize, lengthSize), Math.Max(baseSize, indexSize)) > sizeof(ulong));
        if (version == 0)
        {
            indexSize = 0;
        }

        var count = ReadId(ref reader, version == MaximumVersion);
        for (var i = 0U; i < count && !reader.IsDamaged; i++)
        {
            var item = _result.GetItem(ReadId(ref reader, version == MaximumVersion));
            var place = 0U;
            if (version > 0)
            {
                reader.ReadBits(ReservedBits);
                place = reader.ReadBits(PlaceBits);
            }

            reader.Skip(sizeof(ushort));
            var baseOffset = reader.ReadNumber(baseSize);
            var partCount = reader.ReadUInt16();

            // Parts that do not need any room in the table would be endless work for a small file.
            reader.RejectIf(partCount > 1 && offsetSize + lengthSize + indexSize == 0);
            for (var part = 0; part < partCount && !reader.IsDamaged; part++)
            {
                reader.Skip(indexSize);
                var offset = baseOffset + reader.ReadNumber(offsetSize);
                AddPart(item, place, offset, reader.ReadNumber(lengthSize));
            }
        }
    }

    private void AddPart(FileItem item, uint place, ulong offset, ulong length)
    {
        // The offsets either count from the start of the file or from the start of the data in the
        // description.
        var (start, availableLength) = place == 0
            ? (0, _file.Length)
            : (_itemData ?? default).GetOffsetAndLength(_file.Length);
        if (place > 1 || offset > (ulong)availableLength || length > (ulong)availableLength - offset)
        {
            // Other items can still be good.
            item.HasUnknownFeature = true;
            return;
        }

        // If the length is missing, the rest of the file belongs to the item.
        var usedLength = length == 0
            ? availableLength - (int)offset
            : (int)length;
        if (usedLength > 0)
        {
            var partStart = start + (int)offset;
            item.Data.Add(partStart..(partStart + usedLength));
        }
    }

    private readonly void ReadReferences(ref BoxReader reader)
    {
        var isLarge = reader.ReadVersion(out _) > 0;
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            var content = reader.CreateReader(box);
            var item = _result.GetItem(ReadId(ref content, isLarge));
            var count = content.ReadUInt16();
            for (var i = 0; i < count && !content.IsDamaged; i++)
            {
                var id = ReadId(ref content, isLarge);
                switch (box.Type)
                {
                    case FourCharacterCode.Derived:
                        item.SourceIds.Add(id);
                        break;
                    case FourCharacterCode.Auxiliary:
                        item.MainIds.Add(id);
                        break;
                    case FourCharacterCode.Premultiplied:
                        item.PremultipliedIds.Add(id);
                        break;
                    case FourCharacterCode.Thumbnail:
                        item.IsThumbnail = true;
                        break;
                    default:
                        // For example, the camera data of a picture
                        break;
                }
            }

            reader.RejectIf(content.IsDamaged);
        }
    }

    private readonly void ReadProperties(ref BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            var content = reader.CreateReader(box);
            if (box.Type is FourCharacterCode.PropertyContainer)
            {
                while (content.HasMore)
                {
                    _properties.Add(content.ReadBox());
                }
            }
            else if (box.Type is FourCharacterCode.PropertyAssociation)
            {
                ReadAssociations(ref content);
            }

            reader.RejectIf(content.IsDamaged);
        }
    }

    private readonly void ReadAssociations(ref BoxReader reader)
    {
        const int SmallNumberBits = 7;
        const int LargeNumberBits = 15;
        var version = reader.ReadVersion(out var flags);
        var numberBits = (flags & 1) != 0
            ? LargeNumberBits
            : SmallNumberBits;
        var count = reader.ReadUInt32();
        for (var i = 0U; i < count && !reader.IsDamaged; i++)
        {
            var item = _result.GetItem(ReadId(ref reader, version > 0));
            var propertyCount = reader.ReadByte();
            for (var property = 0; property < propertyCount && !reader.IsDamaged; property++)
            {
                var isEssential = reader.ReadFlag();
                var number = (int)reader.ReadBits(numberBits);

                // The number 0 is only a filler.
                if (number > 0)
                {
                    AddProperty(ref reader, item, number, isEssential);
                }
            }
        }
    }

    private readonly void AddProperty(ref BoxReader reader, FileItem item, int number, bool isEssential)
    {
        if (number > _properties.Count)
        {
            reader.Reject();
            return;
        }

        var box = _properties[number - 1];
        if (!ItemProperties.IsKnown(box.Type))
        {
            item.HasUnknownFeature |= isEssential;
        }
        else if (!item.Properties.Add(box.Type, new BoxReader(_file, box.Content)))
        {
            item.HasUnknownFeature = true;
        }
    }

    private readonly void ReadGroups(ref BoxReader reader)
    {
        while (reader.HasMore)
        {
            var box = reader.ReadBox();
            if (box.Type is not FourCharacterCode.Alternatives)
            {
                continue;
            }

            var content = reader.CreateReader(box);
            content.ReadVersion(out _);
            content.Skip(sizeof(uint));
            var count = content.ReadUInt32();
            var ids = ImmutableArray.CreateBuilder<uint>();
            for (var i = 0U; i < count && !content.IsDamaged; i++)
            {
                ids.Add(content.ReadUInt32());
            }

            reader.RejectIf(content.IsDamaged);
            _result.Alternatives.Add(ids.ToImmutable());
        }
    }

    private void Finish(BoxReader reader)
    {
        _isDamaged = _isDamaged || reader.IsDamaged;
    }
}
