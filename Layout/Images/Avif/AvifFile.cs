using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Layout.Images.Avif;

// The content of an AVIF file: a list of pictures that depend on each other, and animations
internal sealed class AvifFile
{
    // Whether the author prefers the animation, if there is one
    public bool PrefersTracks { get; set; }

    // Whether programs may use the gain maps in the file
    public bool HasToneMapBrand { get; set; }

    // Whether the file has the short variant of the format, in which the data of a gain map do not
    // start with their version
    public bool IsMinimized { get; set; }

    // In the order of the numbers, because the first suitable item counts
    public SortedDictionary<uint, FileItem> Items { get; } = [];

    // The picture to display, or 0
    public uint PrimaryId { get; set; }

    // Lists of items that show the same picture, with the best one first
    public List<ImmutableArray<uint>> Alternatives { get; } = [];

    public List<FileTrack> Tracks { get; } = [];

    // Creates the item if it is not there yet, because the parts of a file can be in any order.
    public FileItem GetItem(uint id)
    {
        if (!Items.TryGetValue(id, out var item))
        {
            item = new FileItem(id);
            Items.Add(id, item);
        }

        return item;
    }
}
