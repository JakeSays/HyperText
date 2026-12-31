using System.Runtime.InteropServices;

namespace HyperText.Painting.Images.Avif;

// The start of a picture from the native decoder, with the memory layout of the structure
// "Dav1dPicture" in the versions 7.x of its interface. The rest of the structure is only for the
// decoder itself.
[StructLayout(LayoutKind.Sequential)]
internal struct Dav1dPicture
{
    // The memory for the whole structure. The decoder needs 272 bytes for it.
    public const int Length = 512;

    // Information that applies to all pictures of the data, and to this one
    public nint SequenceHeader;
    public nint FrameHeader;
    public nint Brightness;
    public nint FirstColor;
    public nint SecondColor;

    // The distances between the starts of two rows, in bytes
    public nint BrightnessStride;
    public nint ColorStride;
    public int Width;
    public int Height;
    public int Layout;
    public int Depth;
}
