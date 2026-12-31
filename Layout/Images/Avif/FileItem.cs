using System;
using System.Collections.Generic;

namespace HyperText.Layout.Images.Avif;

// A picture in an AVIF file, or something that consists of several pictures. The file can also
// contain items for other purposes.
internal sealed class FileItem
{
    public uint Id { get; }

    public FourCharacterCode Type { get; set; }

    // The places of the data in the file, in their order
    public List<Range> Data { get; } = [];

    public ItemProperties Properties { get; set; } = new();

    // The pictures that this one consists of
    public List<uint> SourceIds { get; } = [];

    // The pictures for which this one contains additional data, for example the transparency
    public List<uint> MainIds { get; } = [];

    // The picture with the transparency that is already a part of the colors of this one
    public List<uint> PremultipliedIds { get; } = [];

    public bool IsThumbnail { get; set; }

    // The file demands a feature that we do not know, so programs must not display this item.
    public bool HasUnknownFeature { get; set; }

    public bool IsPicture => Type switch
    {
        FourCharacterCode.CodedPicture or FourCharacterCode.Grid or FourCharacterCode.Overlay => Data.Count > 0 && !HasUnknownFeature,
        FourCharacterCode.Identity => !HasUnknownFeature,
        _ => false,
    };

    public FileItem(uint id)
    {
        Id = id;
    }
}
