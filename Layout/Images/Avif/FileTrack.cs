using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Layout.Images.Avif;

// An animation in an AVIF file, or its transparency
internal sealed class FileTrack
{
    public uint Id { get; set; }

    public FourCharacterCode Handler { get; set; }

    public ItemProperties Properties { get; set; } = new();

    // Whether the track contains pictures that we can read
    public bool HasPictures { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    // The tracks for which this one contains additional data
    public List<uint> MainIds { get; } = [];

    // The track with the transparency that is already a part of the colors of this one, or null
    public uint? PremultipliedId { get; set; }

    // The number of units in a second
    public uint TimeScale { get; set; }

    public ImmutableArray<PictureSample> Samples { get; set; } = [];

    // How long each picture is visible
    public ImmutableArray<TimeSpan> Durations { get; set; } = [];

    // How often the animation should play, or null if it never ends
    public int? LoopCount { get; set; }

    public bool IsMain => HasVisibleContent && MainIds.Count == 0;

    private bool HasVisibleContent => Id != 0
        && HasPictures
        && Samples.Length > 0
        && Handler is FourCharacterCode.PictureHandler or FourCharacterCode.VideoHandler or FourCharacterCode.AuxiliaryVideoHandler;

    // An older file does not contain the kind of the additional data, but transparency is the only
    // common one.
    public bool IsAlpha(FileTrack main)
    {
        return HasVisibleContent && MainIds.Contains(main.Id) && (!Properties.IsAuxiliary || Properties.IsAlpha);
    }
}
