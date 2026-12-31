using System;

namespace HyperText.Layout.Images.Avif;

// A part of an AVIF file with a name. Everything in the file is in such boxes, which can also
// contain each other.
internal readonly struct FileBox
{
    public FourCharacterCode Type { get; }

    // The place of the content in the file, which starts after the length and the type
    public Range Content { get; }

    public FileBox(FourCharacterCode type, Range content)
    {
        Type = type;
        Content = content;
    }
}
