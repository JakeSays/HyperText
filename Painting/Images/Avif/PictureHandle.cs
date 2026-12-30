using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace HyperText.Painting.Images.Avif;

// The memory of a picture from the native decoder
internal sealed unsafe class PictureHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    private readonly Dav1dLibrary _library;

    // The structure is empty until the decoder has filled it.
    public Dav1dPicture* Picture => (Dav1dPicture*)handle;

    public PictureHandle(Dav1dLibrary library)
        : base(true)
    {
        _library = library;
        SetHandle((nint)NativeMemory.AllocZeroed(Dav1dPicture.Length));
    }

    protected override bool ReleaseHandle()
    {
        _library.ReleasePicture(Picture);
        NativeMemory.Free(Picture);
        return true;
    }
}
