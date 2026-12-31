using System.Runtime.InteropServices;

namespace HyperText.Painting.Images.Avif;

// The options of the native decoder, with the memory layout of the structure "Dav1dSettings" in the
// versions 7.x of its interface
[StructLayout(LayoutKind.Sequential)]
internal struct Dav1dSettings
{
    public int ThreadCount;
    public int MaximumDelay;
    public int AppliesGrain;
    public int OperatingPoint;
    public int ReturnsAllLayers;
    public uint MaximumPixelCount;
    public nint AllocatorData;
    public nint AllocatePicture;
    public nint ReleasePicture;
    public nint LoggerData;

    // The decoder writes messages to the console unless this is 0.
    public nint LogMessage;
    public int IsStrict;
    public int ReturnsInvisiblePictures;
    public int Filters;
    public int PictureKinds;

    // Room for later versions
    public ulong ReservedStart;
    public ulong ReservedEnd;
}
