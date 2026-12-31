using System.Runtime.InteropServices;

namespace HyperText.Painting.Images.Avif;

// Coded data for the native decoder, with the memory layout of the structure "Dav1dData" in the
// versions 7.x of its interface
[StructLayout(LayoutKind.Sequential)]
internal struct Dav1dData
{
    public nint Data;
    public nuint Length;
    public nint Owner;
    public long Time;
    public long Duration;
    public long Offset;
    public nuint PacketLength;
    public nint UserData;
    public nint UserDataOwner;
}
